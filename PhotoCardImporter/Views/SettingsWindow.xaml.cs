using System.Windows;
using PhotoCardImporter.ViewModels;

namespace PhotoCardImporter.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            if (DataContext is SettingsViewModel vm)
                vm.RequestClose += (_, _) => Close();
        };
    }
}

