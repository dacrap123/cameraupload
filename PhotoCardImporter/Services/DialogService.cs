using System;
using System.Windows;
using Forms = System.Windows.Forms;
using PhotoCardImporter.Models;
using PhotoCardImporter.Views;

namespace PhotoCardImporter.Services;

public sealed class DialogService : IDialogService
{
    public string? PickFolder(string title, string? initialPath = null)
    {
        using var dialog = new Forms.FolderBrowserDialog
        {
            Description = title,
            UseDescriptionForTitle = true,
            SelectedPath = string.IsNullOrWhiteSpace(initialPath) ? "" : initialPath,
            ShowNewFolderButton = true
        };

        return dialog.ShowDialog() == Forms.DialogResult.OK ? dialog.SelectedPath : null;
    }

    public void ShowInfo(string title, string message)
        => System.Windows.MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);

    public void ShowWarning(string title, string message)
        => System.Windows.MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);

    public void ShowError(string title, string message)
        => System.Windows.MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);

    public bool Confirm(string title, string message)
        => System.Windows.MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    public bool ConfirmDeleteOriginals(DetectedDrive drive, int fileCount)
    {
        var dlg = new DeleteDialog
        {
            Owner = System.Windows.Application.Current.MainWindow
        };
        dlg.SetData(drive, fileCount);
        return dlg.ShowDialog() == true;
    }
}
