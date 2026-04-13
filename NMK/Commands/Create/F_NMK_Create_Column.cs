using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Revit.Async;

namespace NMK.Commands.Create;

/// <summary>Create a new structural column at user-selected point.</summary>
public static class F_NMK_Create_Column
{
  public static async Task<(bool Ok, string Message)> ExecuteAsync(UIApplication uiapp)
  {
    await RevitTask.RunAsync(app =>
    {
      Document doc = app.ActiveUIDocument.Document;
      using var transaction = new Transaction(doc, "NMK: CREATE column");
      transaction.Start();

      FamilySymbol? columnType = new FilteredElementCollector(doc)
        .OfClass(typeof(FamilySymbol))
        .OfCategory(BuiltInCategory.OST_StructuralColumns)
        .Cast<FamilySymbol>()
        .FirstOrDefault();

      if (columnType == null)
      {
        transaction.RollBack();
        throw new InvalidOperationException("Không có family cột kết cấu.");
      }

      if (!columnType.IsActive)
      {
        columnType.Activate();
        doc.Regenerate();
      }

      Level? level = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>().FirstOrDefault();
      if (level == null)
      {
        transaction.RollBack();
        throw new InvalidOperationException("Không có Level.");
      }

      XYZ point = app.ActiveUIDocument.Selection.PickPoint("Chọn điểm đặt cột (CREATE)");
      doc.Create.NewFamilyInstance(point, columnType, level, StructuralType.Column);
      transaction.Commit();
    }).ConfigureAwait(false);

    return (true, "Đã tạo cột.");
  }
}
