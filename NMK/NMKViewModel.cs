using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI.Selection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit.Async;

namespace NMK
{
  public partial class NMKViewModel : ObservableObject
  {
    public NMKViewModel()
    {
      // Initialize any necessary properties or commands here.
    }

    [ObservableProperty]
    private string _inputText = string.Empty;

    [RelayCommand]
    private async Task CreateColumn()
    {
      try
      {
        await RevitTask.RunAsync((uiapp) =>
        {
          Document doc = uiapp.ActiveUIDocument.Document;
          using (var transaction = new Transaction(doc, "Create Column"))
          {
            transaction.Start();
            // select first type of column family
            FamilySymbol columnType = new FilteredElementCollector(doc)
              .OfClass(typeof(FamilySymbol))
              .OfCategory(BuiltInCategory.OST_StructuralColumns)
              .FirstOrDefault() as FamilySymbol;

            // selec level to place the column on
            Level level = new FilteredElementCollector(doc)
              .OfClass(typeof(Level))
              .FirstOrDefault() as Level;

            Selection selection = uiapp.ActiveUIDocument.Selection;
            var point = selection.PickPoint("Select a point to place the column");

            doc.Create.NewFamilyInstance(point, columnType, level, StructuralType.Column);

            transaction.Commit();
          }
        });
      }
      catch (Exception ex)
      {
        System.Windows.MessageBox.Show($"An error occurred: {ex.Message}", "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
      }
    }
  }
}
