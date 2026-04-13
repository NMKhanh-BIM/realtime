using System.Collections.Concurrent;
using System.Net.WebSockets;
using Supabase;
using Supabase.Realtime.Interfaces;
using Supabase.Realtime.PostgresChanges;

namespace NMK;

/// <summary>Đọc <c>messages.revit_status = pending</c> qua Supabase Realtime (push, không poll).</summary>
public sealed class NMKMessageSyncService : IDisposable
{
  readonly ConcurrentDictionary<Guid, NMKMessageRow> _pending = new();
  Client? _client;
  IRealtimeChannel? _realtimeChannel;
  Guid? _topicIdFilter;
  bool _started;
  bool _disposed;

  public IReadOnlyDictionary<Guid, NMKMessageRow> Pending => _pending;

  public event Action? PendingChanged;

  public bool IsStarted => _started;

  public async Task StartAsync(NMKSupabaseConfig config)
  {
    if (_started)
      return;

    if (!config.IsValid)
      throw new InvalidOperationException("nmk.supabase.json: cần SupabaseUrl + SupabaseKey.");

    _topicIdFilter = config.ParsedTopicId;

    var options = new SupabaseOptions { AutoConnectRealtime = true };
    _client = new Client(config.SupabaseUrl, config.SupabaseKey, options);
    await _client.InitializeAsync().ConfigureAwait(false);

    await RefreshAsync().ConfigureAwait(false);

    // Đăng ký Realtime — nhận push khi có INSERT/UPDATE trên bảng messages
    _realtimeChannel = _client.Realtime.Channel("realtime", "public", "messages");
    _realtimeChannel.Register(new PostgresChangesOptions("public", "messages"));
    _realtimeChannel.AddPostgresChangeHandler(
      PostgresChangesOptions.ListenType.All,
      (channel, change) =>
      {
        if (_disposed) return;
        try
        {
          var row = change.Model<NMKMessageRow>();
          if (row == null) return;
          if (_topicIdFilter.HasValue && row.TopicId != _topicIdFilter.Value) return;

          if (row.RevitStatus == "pending")
          {
            _pending[row.Id] = row;
            System.Diagnostics.Debug.WriteLine($"NMK Realtime: pending message - {row.Action}: {row.Content}");
            PendingChanged?.Invoke();
          }
          else if (_pending.TryRemove(row.Id, out _))
          {
            System.Diagnostics.Debug.WriteLine($"NMK Realtime: message {row.Id} no longer pending ({row.RevitStatus})");
            PendingChanged?.Invoke();
          }
        }
        catch (Exception ex)
        {
          System.Diagnostics.Debug.WriteLine($"NMK Realtime handler error: {ex.Message}");
        }
      });
    await _realtimeChannel.Subscribe().ConfigureAwait(false);

    _started = true;
  }

  async Task RefreshAsync()
  {
    if (_client == null)
      return;

    var q = _client.From<NMKMessageRow>().Where(x => x.RevitStatus == "pending");
    if (_topicIdFilter.HasValue)
      q = q.Where(x => x.TopicId == _topicIdFilter.Value);

    var result = await q
      .Order(x => x.CreatedAt, Supabase.Postgrest.Constants.Ordering.Descending)
      .Get()
      .ConfigureAwait(false);

    var prevIds = _pending.Keys.ToHashSet();
    var pendingCount = result?.Models?.Count ?? 0;
    System.Diagnostics.Debug.WriteLine($"NMK Service: RefreshAsync found {pendingCount} pending messages");

    _pending.Clear();
    var hasNewMessages = false;
    
    if (result?.Models != null)
    {
      foreach (var row in result.Models)
      {
        _pending[row.Id] = row;
        if (!prevIds.Contains(row.Id))
        {
          hasNewMessages = true;
          System.Diagnostics.Debug.WriteLine($"NMK Service: NEW pending message - {row.Action}: {row.Content}");
        }
      }
    }

    // Trigger if there are new messages OR if pending count changed
    if (hasNewMessages || pendingCount != prevIds.Count)
    {
      System.Diagnostics.Debug.WriteLine($"NMK Service: Triggering PendingChanged event (new: {hasNewMessages}, count changed: {pendingCount != prevIds.Count})");
      PendingChanged?.Invoke();
    }
  }

  public async Task<List<NMKMessageRow>> GetAllMessagesAsync(int limit = 50)
  {
    if (_client == null)
      return new List<NMKMessageRow>();

    try
    {
      // Lấy tất cả messages (không chỉ pending) để hiển thị toàn bộ lịch sử
      // Tránh dùng toán tử != vì Postgrest C# không hỗ trợ
      if (_topicIdFilter.HasValue)
      {
        var result = await _client.From<NMKMessageRow>()
          .Where(x => x.TopicId == _topicIdFilter.Value)
          .Order(x => x.CreatedAt, Supabase.Postgrest.Constants.Ordering.Ascending)
          .Limit(limit)
          .Get()
          .ConfigureAwait(false);
        return result?.Models ?? new List<NMKMessageRow>();
      }
      else
      {
        var result = await _client.From<NMKMessageRow>()
          .Order(x => x.CreatedAt, Supabase.Postgrest.Constants.Ordering.Ascending)
          .Limit(limit)
          .Get()
          .ConfigureAwait(false);
        return result?.Models ?? new List<NMKMessageRow>();
      }
    }
    catch (Exception ex)
    {
      System.Diagnostics.Debug.WriteLine($"NMK GetAllMessages lỗi: {ex.Message}");
      return new List<NMKMessageRow>();
    }
  }

  public async Task SetRevitStatusAsync(Guid messageId, string status)
  {
    if (_client == null)
      return;

    await _client
      .From<NMKMessageRow>()
      .Where(x => x.Id == messageId)
      .Set(x => x.RevitStatus, status)
      .Update()
      .ConfigureAwait(false);

    // Update local dictionary but don't remove
    if (_pending.TryGetValue(messageId, out var msg))
    {
      msg.RevitStatus = status;
    }

    PendingChanged?.Invoke();
  }

  public void Dispose()
  {
    _disposed = true;
    try
    {
      _realtimeChannel?.Unsubscribe();
    }
    catch { }

    _realtimeChannel = null;
    try
    {
      _client?.Realtime?.Disconnect(WebSocketCloseStatus.NormalClosure, "NMK");
    }
    catch { }

    _client = null;
    _started = false;
    _pending.Clear();
  }
}
