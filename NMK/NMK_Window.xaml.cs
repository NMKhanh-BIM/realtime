using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace NMK
{
  /// <summary>
  /// Interaction logic for NMK_Window.xaml
  /// </summary>
  public partial class NMK_Window : Window
  {
    public NMKViewModel VM { get; set; }

    public NMK_Window()
    {
      InitializeComponent();
      this.DataContext = VM = new NMKViewModel();
    }
  }
}
