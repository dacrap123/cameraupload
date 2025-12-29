using System.Windows;

namespace PhotoCardImporter.Views;

public partial class PreviewWindow : Window
{
    public PreviewWindow()
    {
        InitializeComponent();
    }

    private void Done_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}

