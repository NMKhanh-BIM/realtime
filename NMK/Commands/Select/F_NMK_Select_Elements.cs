using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Revit.Async;

namespace NMK.Commands.Select;

/// <summary>Select elements với filter thông minh theo category, type, family, size.</summary>
public static class F_NMK_Select_Elements
{
  public static async Task<(bool Ok, string Message)> ExecuteAsync(UIApplication uiapp, string content)
  {
    var parser = NMKSelectionParser.Parse(content);
    
    if (!parser.Category.HasValue)
    {
      return (false, "Không nhận diện được loại đối tượng. Hãy chỉ rõ: cột, tường, sàn, dầm, cửa, v.v.");
    }

    var tokens = ExtractFilterTokens(content);

    List<ElementId> selectedIds = new List<ElementId>();
    await RevitTask.RunAsync(app =>
    {
      Document doc = app.ActiveUIDocument.Document;
      
      var collector = new FilteredElementCollector(doc)
        .OfCategory(parser.Category.Value)
        .WhereElementIsNotElementType();

      var elements = collector.ToList();

      // Lọc theo chuỗi tìm kiếm nếu có token
      if (tokens.Count > 0)
      {
        elements = elements.Where(e =>
        {
          var searchStr = BuildElementSearchString(e, doc);
          return tokens.All(t => searchStr.Contains(t, StringComparison.OrdinalIgnoreCase));
        }).ToList();
      }

      if (elements.Count == 0)
      {
        throw new InvalidOperationException($"Không tìm thấy đối tượng phù hợp với tiêu chí: {content}");
      }

      selectedIds = elements.Select(e => e.Id).ToList();
      app.ActiveUIDocument.Selection.SetElementIds(selectedIds);
    }).ConfigureAwait(false);

    return selectedIds.Count > 0 
      ? (true, $"Đã chọn {selectedIds.Count} đối tượng.") 
      : (false, "Không có đối tượng nào được chọn.");
  }

  // ════════════════════════════════════════════════════════════════════════════
  // FILTER TOKENS — loại bỏ từ action và category khỏi nội dung lệnh
  // ════════════════════════════════════════════════════════════════════════════

  private static readonly HashSet<string> _actionStopWords = new(StringComparer.OrdinalIgnoreCase)
  {
    "select", "chọn", "chon", "tìm", "tim", "find", "pick", "choose",
    "lọc", "loc", "filter", "get", "lấy", "lay", "show", "hiện", "hien",
    "all", "tất", "tat", "hết", "het", "cả", "ca", "những", "nhung",
  };

  /// <summary>
  /// Tách token có nghĩa từ nội dung lệnh — bỏ action words và category keywords.
  /// </summary>
  private static List<string> ExtractFilterTokens(string content)
  {
    // Build combined stop word set: actions + all category keywords
    var stopWords = new HashSet<string>(_actionStopWords, StringComparer.OrdinalIgnoreCase);
    foreach (var k in NMKSelectionParser.CategoryKeywords.Keys)
      stopWords.Add(k);

    return content
      .ToLowerInvariant()
      .Split(new[] { ' ', '\t', ',', '.', '!', '?', ';', ':', '(', ')', '[', ']', '/', '"', '\'' },
             StringSplitOptions.RemoveEmptyEntries)
      .Where(t => t.Length >= 2 && !stopWords.Contains(t))
      .Distinct()
      .ToList();
  }

  // ════════════════════════════════════════════════════════════════════════════
  // BUILD SEARCH STRING — ghép tất cả thông tin element thành 1 chuỗi để tìm
  // ════════════════════════════════════════════════════════════════════════════

  /// <summary>
  /// Ghép tên type, family, level, mark và tất cả giá trị parameter thành một chuỗi.
  /// Dùng để tìm kiếm theo bất kỳ thông tin nào của element.
  /// </summary>
  private static string BuildElementSearchString(Element element, Document doc)
  {
    var sb = new System.Text.StringBuilder();

    // Tên instance
    if (!string.IsNullOrEmpty(element.Name))
      sb.Append(' ').Append(element.Name);

    // Tên type
    var typeName = GetTypeName(element, doc);
    if (!string.IsNullOrEmpty(typeName))
      sb.Append(' ').Append(typeName);

    // Tên family
    var familyName = GetFamilyName(element, doc);
    if (!string.IsNullOrEmpty(familyName))
      sb.Append(' ').Append(familyName);

    // Tên level (thử nhiều BIP phổ biến)
    try
    {
      var levelBips = new[]
      {
        BuiltInParameter.FAMILY_LEVEL_PARAM,
        BuiltInParameter.LEVEL_PARAM,
        BuiltInParameter.WALL_BASE_CONSTRAINT,
        BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM,
      };
      foreach (var bip in levelBips)
      {
        var lp = element.get_Parameter(bip);
        if (lp?.StorageType == StorageType.ElementId)
        {
          var level = doc.GetElement(lp.AsElementId()) as Level;
          if (level != null)
          {
            sb.Append(' ').Append(level.Name);
            break;
          }
        }
      }
    }
    catch { }

    // Tất cả instance parameters
    AppendParameters(sb, element.Parameters);

    // Tất cả type parameters
    try
    {
      var typeId = element.GetTypeId();
      if (typeId != ElementId.InvalidElementId)
      {
        var elementType = doc.GetElement(typeId);
        if (elementType != null)
          AppendParameters(sb, elementType.Parameters);
      }
    }
    catch { }

    return sb.ToString();
  }

  private static void AppendParameters(System.Text.StringBuilder sb, ParameterSet parameters)
  {
    if (parameters == null) return;
    foreach (Parameter p in parameters)
    {
      try
      {
        var name = p.Definition?.Name;
        if (!string.IsNullOrEmpty(name))
          sb.Append(' ').Append(name);

        var val = p.StorageType == StorageType.String
          ? p.AsString()
          : p.AsValueString();
        if (!string.IsNullOrEmpty(val))
          sb.Append(' ').Append(val);
      }
      catch { }
    }
  }


  private static string? GetTypeName(Element element, Document doc)
  {
    try
    {
      var typeId = element.GetTypeId();
      if (typeId != ElementId.InvalidElementId)
      {
        var elementType = doc.GetElement(typeId) as ElementType;
        return elementType?.Name;
      }
    }
    catch { }
    return element.Name;
  }

  private static string? GetFamilyName(Element element, Document doc)
  {
    try
    {
      if (element is FamilyInstance fi)
      {
        return fi.Symbol?.FamilyName;
      }
      
      var typeId = element.GetTypeId();
      if (typeId != ElementId.InvalidElementId)
      {
        var elementType = doc.GetElement(typeId) as ElementType;
        if (elementType != null)
        {
          return elementType.FamilyName;
        }
      }
    }
    catch { }
    return null;
  }
}
