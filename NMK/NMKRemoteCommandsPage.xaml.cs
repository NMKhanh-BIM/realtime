using System.Windows.Controls;

namespace NMK;

public partial class NMKRemoteCommandsPage : Page
{
  readonly NMKRemoteCommandsViewModel _vm;

  public NMKRemoteCommandsPage()
  {
    InitializeComponent();
    DataContext = _vm = new NMKRemoteCommandsViewModel();
  }

  async void Page_Loaded(object sender, System.Windows.RoutedEventArgs e)
  {
    await _vm.TryConnectAsync().ConfigureAwait(true);
  }
}
