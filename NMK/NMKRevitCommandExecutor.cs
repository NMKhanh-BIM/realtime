using System.Text.RegularExpressions;
using Autodesk.Revit.UI;
using NMK.Commands.Select;
using NMK.Commands.Create;
using NMK.Commands.Delete;

namespace NMK;

/// <summary>Xử lý các lệnh từ NMKMobile: SELECT|CREATE|DELETE với hỗ trợ nhiều category.</summary>
public static class NMKRevitCommandExecutor
{
  // Từ khóa nhận diện category
  private static readonly Regex ElementKeywords = new(
    @"\b(cot|cột|column|tuong|tường|wall|san|sàn|floor|slab|dam|dầm|beam|mong|móng|foundation|footing|" +
    @"cua|cửa|door|window|mai|mái|roof|tran|trần|ceiling|stair|railing|" +
    @"ong|ống|pipe|duct|gio|gió|conduit|tray|den|đèn|light|lighting|" +
    @"furniture|model|parking|site|road|duong|đường|plumbing|electrical|fixture)\b",
    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

  /// <summary>Trả về loại command: select_elements | create_column | delete_column</summary>
  public static string ResolveCommand(string? action, string content)
  {
    if (string.IsNullOrWhiteSpace(content))
      return "";

    // Kiểm tra có từ khóa element không
    bool hasElementKeyword = ElementKeywords.IsMatch(content);
    if (!hasElementKeyword)
      return "";

    var actionUpper = (action ?? "").Trim().ToUpperInvariant();

    return actionUpper switch
    {
      "SELECT" => "select_elements",
      "CREATE" => "create_column",  // Giữ lại tạm cho cột
      "DELETE" => "delete_column",  // Giữ lại tạm cho cột
      _ => "",
    };
  }

  public static async Task<(bool Ok, string Message)> ExecuteAsync(
    UIApplication uiapp,
    string? action,
    string content)
  {
    string cmd = ResolveCommand(action, content);
    if (string.IsNullOrEmpty(cmd))
      return (false, "Cần action SELECT/CREATE/DELETE và chỉ rõ loại đối tượng (cột, tường, sàn, v.v.)");

    try
    {
      return cmd switch
      {
        "select_elements" => await F_NMK_Select_Elements.ExecuteAsync(uiapp, content).ConfigureAwait(false),
        "create_column" => await F_NMK_Create_Column.ExecuteAsync(uiapp).ConfigureAwait(false),
        "delete_column" => await F_NMK_Delete_Column.ExecuteAsync(uiapp).ConfigureAwait(false),
        _ => (false, "Unknown command"),
      };
    }
    catch (Exception ex)
    {
      return (false, ex.Message);
    }
  }
}
