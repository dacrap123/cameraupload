using PhotoCardImporter.Models;

namespace PhotoCardImporter.Services;

public interface IDialogService
{
    string? PickFolder(string title, string? initialPath = null);
    void ShowInfo(string title, string message);
    void ShowWarning(string title, string message);
    void ShowError(string title, string message);
    bool Confirm(string title, string message);
    bool ConfirmDeleteOriginals(DetectedDrive drive, int fileCount);
}

