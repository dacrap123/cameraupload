using System.Windows;
using PhotoCardImporter.Models;

namespace PhotoCardImporter.Views;

public partial class DeleteDialog : Window
{
    public DeleteDialog()
    {
        InitializeComponent();
    }

    public void SetData(DetectedDrive drive, int fileCount)
    {
        DriveText.Text = $"This will delete {fileCount} files from {drive.DriveLetter} ({drive.VolumeLabel ?? "No label"}).";
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }
}

