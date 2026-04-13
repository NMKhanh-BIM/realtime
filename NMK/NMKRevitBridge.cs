using Autodesk.Revit.UI;

namespace NMK;

/// <summary>Tham chiếu UIApplication để ViewModel / service gọi Revit API an toàn.</summary>
public static class NMKRevitBridge
{
  public static UIApplication? UiApp { get; set; }
}
