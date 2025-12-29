using System.Windows;
using PhotoCardImporter.ViewModels;

namespace PhotoCardImporter;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        Loaded += (_, _) =>
        {
            if (DataContext is MainViewModel vm)
                vm.RequestOpenSettings += (_, _) => ((App)System.Windows.Application.Current).ShowSettings();
        };
    }
}
