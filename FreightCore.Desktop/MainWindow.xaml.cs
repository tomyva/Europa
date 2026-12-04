using FreightCore.Desktop.ViewModels;
using System.Windows;

namespace FreightCore.Desktop;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
