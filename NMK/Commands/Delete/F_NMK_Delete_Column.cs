using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using Revit.Async;

namespace NMK.Commands.Delete;

/// <summary>Delete a user-selected structural column.</summary>
public static class F_NMK_Delete_Column
{
  sealed class StructuralColumnFilter : ISelectionFilter
  {
    public bool AllowElement(Element elem) =>
      elem is FamilyInstance fi && fi.StructuralType == StructuralType.Column;

    public bool AllowReference(Reference reference, XYZ position) => false;
  }

  public static async Task<(bool Ok, string Message)> ExecuteAsync(UIApplication uiapp)
  {
    await RevitTask.RunAsync(app =>
    {
      Document doc = app.ActiveUIDocument.Document;
      Reference r = app.ActiveUIDocument.Selection.PickObject(
        ObjectType.Element,
        new StructuralColumnFilter(),
        "Chọn cột cần xóa (DELETE)");

      using var transaction = new Transaction(doc, "NMK: DELETE column");
      transaction.Start();
      doc.Delete(r.ElementId);
      transaction.Commit();
    }).ConfigureAwait(false);

    return (true, "Đã xóa cột.");
  }
}
