using Autodesk.Revit.UI;

namespace NMK;

/// <summary>Revit registers dockable panes with an <see cref="IDockablePaneProvider"/> instance.</summary>
public sealed class NMKRemoteCommandsPaneProvider : IDockablePaneProvider
{
  public void SetupDockablePane(DockablePaneProviderData data)
  {
    data.FrameworkElement = new NMKRemoteCommandsPage();
    data.InitialState = new DockablePaneState
    {
      DockPosition = DockPosition.Tabbed,
      TabBehind = DockablePanes.BuiltInDockablePanes.ProjectBrowser,
    };
  }
}
