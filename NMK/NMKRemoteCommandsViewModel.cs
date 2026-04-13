using System.Collections.ObjectModel;
using System.Windows.Threading;
using Autodesk.Revit.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace NMK;

public sealed partial class NMKPendingItem : ObservableObject
{
  public Guid Id { get; init; }
  public string Content { get; init; } = "";
  public string? Action { get; init; }
  public DateTimeOffset? CreatedAt { get; init; }
  public string Role { get; init; } = "user";
  
  [ObservableProperty]
  private string? _revitStatus;
  
  [ObservableProperty]
  private DateTimeOffset? _updatedAt;
}

public partial class NMKRemoteCommandsViewModel : ObservableObject
{
  readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

  public ObservableCollection<NMKPendingItem> Queue { get; } = new();

  [ObservableProperty]
  private NMKPendingItem? _selectedItem;

  [ObservableProperty]
  private string _statusText = "Chưa kết nối.";

  [ObservableProperty]
  private bool _isBusy;

  public NMKRemoteCommandsViewModel()
  {
    NMKRemoteCommandRuntime.Service.PendingChanged += OnPendingChanged;
  }

  void OnPendingChanged()
  {
    System.Diagnostics.Debug.WriteLine("NMK: PendingChanged event triggered");
    // Must dispatch to UI thread
    _dispatcher.BeginInvoke(async () =>
    {
      System.Diagnostics.Debug.WriteLine("NMK: Starting RefreshAll...");
      await RefreshAll();
      System.Diagnostics.Debug.WriteLine("NMK: RefreshAll completed, starting AutoExecute...");
      await AutoExecutePendingCommandsAsync();
      System.Diagnostics.Debug.WriteLine("NMK: AutoExecute completed");
    });
  }

  async Task RefreshAll()
  {
    try
    {
      var allMessages = await NMKRemoteCommandRuntime.Service.GetAllMessagesAsync(50).ConfigureAwait(true);

      // Upsert: cập nhật status tại chỗ, thêm mới — không Queue.Clear() để tin nhắn không biến mất
      // Chỉ hiển thị user messages — bỏ system auto-reply ra khỏi panel NMK
      var existingById = Queue.ToDictionary(q => q.Id);

      foreach (var m in allMessages)
      {
        // Bỏ qua system messages: chỉ lệnh người dùng mới hiển trong panel Revit
        if (m.Role != "user") continue;

        if (existingById.TryGetValue(m.Id, out var existing))
        {
          // Cập nhật status tại chỗ — item không bị xóa khỏi danh sách
          existing.RevitStatus = m.RevitStatus;
          existing.UpdatedAt = DateTimeOffset.UtcNow;
        }
        else
        {
          Queue.Add(new NMKPendingItem
          {
            Id = m.Id,
            Content = m.Content,
            Action = m.Action,
            CreatedAt = m.CreatedAt,
            RevitStatus = m.RevitStatus,
            UpdatedAt = DateTimeOffset.UtcNow,
            Role = m.Role
          });
        }
      }
    }
    catch (Exception ex)
    {
      // Giữ nguyên Queue khi lỗi — không fallback sang Service.Pending (chỉ có pending items)
      System.Diagnostics.Debug.WriteLine($"NMK: RefreshAll lỗi: {ex.Message}");
    }
  }

  async Task AutoExecutePendingCommandsAsync()
  {
    if (IsBusy) 
    {
      System.Diagnostics.Debug.WriteLine("NMK: AutoExecute skipped - IsBusy");
      return;
    }

    var ui = NMKRevitBridge.UiApp;
    if (ui == null) 
    {
      System.Diagnostics.Debug.WriteLine("NMK: AutoExecute skipped - UIApp is null");
      return;
    }

    // Only execute user-role messages explicitly queued for Revit (revit_status = "pending")
    // Ignore system messages and regular chat messages (null status)
    var pendingItems = Queue
      .Where(x => x.Role == "user" && x.RevitStatus == "pending")
      .ToList();

    if (pendingItems.Count == 0) return;
    
    System.Diagnostics.Debug.WriteLine($"NMK: Found {pendingItems.Count} pending USER commands to execute");
    
    // Lock the ENTIRE batch - prevents re-entrant execution from PendingChanged callbacks
    // that fire between iterations when SetRevitStatusAsync triggers PendingChanged.
    IsBusy = true;
    try
    {
      foreach (var item in pendingItems)
      {
        System.Diagnostics.Debug.WriteLine($"NMK: Executing command: {item.Action} - {item.Content}");
        await ExecuteCommandAsync(item, ui);
      }
    }
    finally
    {
      IsBusy = false;
    }
  }

  public async Task TryConnectAsync()
  {
    if (NMKRemoteCommandRuntime.Service.IsStarted)
    {
      StatusText = "Đã kết nối - Hiển thị tất cả messages.";
      await RefreshAll();
      return;
    }

    var config = NMKSupabaseConfig.TryLoadFromAddinFolder();
    if (config == null || !config.IsValid)
    {
      StatusText = "Thiếu nmk.supabase.json cạnh NMK.dll.";
      return;
    }

    try
    {
      StatusText = "Dang ket noi…";
      await NMKRemoteCommandRuntime.Service.StartAsync(config).ConfigureAwait(true);
      StatusText = "OK — bang messages (poll 2s).";
      await RefreshAll();
    }
    catch (Exception ex)
    {
      StatusText = "Lỗi: " + ex.Message;
    }
  }

  private async Task ExecuteCommandAsync(NMKPendingItem item, UIApplication uiApp)
  {
    // IsBusy is managed by the caller (AutoExecutePendingCommandsAsync) for the whole batch.
    var id = item.Id;
    
    try
    {
      StatusText = $"Đang thực hiện: {item.Action} - {item.Content}";
      System.Diagnostics.Debug.WriteLine($"NMK: ExecuteCommandAsync start: {item.Action} - {item.Content}");
      
      var (ok, msg) = await NMKRevitCommandExecutor
        .ExecuteAsync(uiApp, item.Action, item.Content)
        .ConfigureAwait(true);

      System.Diagnostics.Debug.WriteLine($"NMK: Execution result: {ok} - {msg}");

      var newStatus = ok ? "completed" : "failed";
      await NMKRemoteCommandRuntime.Service
        .SetRevitStatusAsync(id, newStatus)
        .ConfigureAwait(true);

      // Update local item status
      item.RevitStatus = newStatus;
      item.UpdatedAt = DateTimeOffset.UtcNow;

      StatusText = ok ? $"✓ Hoàn thành: {msg}" : $"✗ Lỗi: {msg}";
    }
    catch (Exception ex)
    {
      System.Diagnostics.Debug.WriteLine($"NMK: Execution error: {ex.Message}");
      await NMKRemoteCommandRuntime.Service.SetRevitStatusAsync(id, "failed").ConfigureAwait(true);
      item.RevitStatus = "failed";
      item.UpdatedAt = DateTimeOffset.UtcNow;
      StatusText = $"✗ Lỗi: {ex.Message}";
    }
  }
}
