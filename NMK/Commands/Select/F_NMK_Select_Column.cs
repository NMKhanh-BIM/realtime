using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Revit.Async;

namespace NMK.Commands.Select;

/// <summary>Auto-select all structural columns in the active document.</summary>
public static class F_NMK_Select_Column
{
  public static async Task<(bool Ok, string Message)> ExecuteAsync(UIApplication uiapp)
  {
    List<ElementId> selectedIds = new List<ElementId>();
    await RevitTask.RunAsync(app =>
    {
      Document doc = app.ActiveUIDocument.Document;
      
      // Auto-select all structural columns in the document
      var allColumns = new FilteredElementCollector(doc)
        .OfClass(typeof(FamilyInstance))
        .OfCategory(BuiltInCategory.OST_StructuralColumns)
        .Cast<FamilyInstance>()
        .Where(fi => fi.StructuralType == StructuralType.Column)
        .Select(fi => fi.Id)
        .ToList();

      if (allColumns.Count == 0)
      {
        throw new InvalidOperationException("Không tìm thấy cột kết cấu nào trong dự án.");
      }

      selectedIds = allColumns;
      app.ActiveUIDocument.Selection.SetElementIds(allColumns);
    }).ConfigureAwait(false);

    return selectedIds.Count > 0 
      ? (true, $"Đã chọn {selectedIds.Count} cột.") 
      : (false, "Không có cột nào được chọn.");
  }
}
