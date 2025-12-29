using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Collections.ObjectModel;
using PhotoCardImporter.Core;
using PhotoCardImporter.Models;
using PhotoCardImporter.Services;
using PhotoCardImporter.Utilities;

namespace PhotoCardImporter.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly ILogger _logger;
    private readonly SettingsService _settingsService;
    private readonly IDialogService _dialogService;
    private readonly MediaScannerService _scanner;
    private readonly ImportService _importer;
    private readonly DeleteService _deleter;

    private AppSettings _settings;
    private CancellationTokenSource? _cts;
    private ScanResult? _scanResult;
    private ImportSummary? _lastImportSummary;
    private DetectedDrive? _drive;
    private int _selectedCount;

    private readonly ObservableCollection<MediaItemViewModel> _mediaItems = new();

    private string _statusText = "Waiting for SD card…";
    private bool _isBusy;
    private long _scanTotalBytes;
    private int _scanCount;
    private string? _scanRoot;

    private int _progressPercent;
    private string _progressText = "";
    private string _currentFileText = "";

    public MainViewModel(
        ILogger logger,
        SettingsService settingsService,
        IDialogService dialogService,
        MediaScannerService scanner,
        ImportService importer,
        DeleteService deleter,
        AppSettings settings)
    {
        _logger = logger;
        _settingsService = settingsService;
        _dialogService = dialogService;
        _scanner = scanner;
        _importer = importer;
        _deleter = deleter;
        _settings = settings;

        DestinationFolder = settings.DestinationFolder ?? "";
        RememberDestination = settings.RememberDestination;

        BrowseDestinationCommand = new RelayCommand(BrowseDestination, () => !IsBusy);
        ImportCommand = new AsyncRelayCommand(ImportAsync, () => !IsBusy && _drive is not null && _scanResult is not null && SelectedCount > 0);
        CancelCommand = new RelayCommand(Cancel, () => IsBusy);
        OpenSettingsCommand = new RelayCommand(OpenSettings);
        SelectAllCommand = new RelayCommand(SelectAll, () => MediaItems.Count > 0);
        SelectNoneCommand = new RelayCommand(SelectNone, () => MediaItems.Count > 0);
        ViewLogCommand = new RelayCommand(ViewLog);
        CopySummaryCommand = new RelayCommand(CopySummary, () => _lastImportSummary is not null);
    }

    public event EventHandler? RequestOpenSettings;
    public RelayCommand BrowseDestinationCommand { get; }
    public AsyncRelayCommand ImportCommand { get; }
    public RelayCommand CancelCommand { get; }
    public RelayCommand OpenSettingsCommand { get; }
    public RelayCommand SelectAllCommand { get; }
    public RelayCommand SelectNoneCommand { get; }
    public RelayCommand ViewLogCommand { get; }
    public RelayCommand CopySummaryCommand { get; }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                BrowseDestinationCommand.RaiseCanExecuteChanged();
                CancelCommand.RaiseCanExecuteChanged();
                ImportCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public DetectedDrive? CurrentDrive
    {
        get => _drive;
        private set
        {
            if (SetProperty(ref _drive, value))
            {
                OnPropertyChanged(nameof(DriveDisplay));
                ImportCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string DriveDisplay
        => CurrentDrive is null
            ? "No card"
            : $"{CurrentDrive.DriveLetter}  •  {(string.IsNullOrWhiteSpace(CurrentDrive.VolumeLabel) ? "No label" : CurrentDrive.VolumeLabel)}";

    public string DestinationFolder { get; set; }

    public bool RememberDestination { get; set; }

    public int ScanCount
    {
        get => _scanCount;
        private set => SetProperty(ref _scanCount, value);
    }

    public long ScanTotalBytes
    {
        get => _scanTotalBytes;
        private set => SetProperty(ref _scanTotalBytes, value);
    }

    public string ScanRoot
    {
        get => _scanRoot ?? "";
        private set => SetProperty(ref _scanRoot, value);
    }

    public int ProgressPercent
    {
        get => _progressPercent;
        private set => SetProperty(ref _progressPercent, value);
    }

    public string ProgressText
    {
        get => _progressText;
        private set => SetProperty(ref _progressText, value);
    }

    public string CurrentFileText
    {
        get => _currentFileText;
        private set => SetProperty(ref _currentFileText, value);
    }

    public string SummaryText
    {
        get
        {
            if (_lastImportSummary is null)
                return "";

            return $"Copied: {_lastImportSummary.CopiedCount}   •   Skipped: {_lastImportSummary.SkippedCount}   •   Errors: {_lastImportSummary.ErrorCount}";
        }
    }

    public ObservableCollection<MediaItemViewModel> MediaItems => _mediaItems;

    public int SelectedCount
    {
        get => _selectedCount;
        private set
        {
            if (SetProperty(ref _selectedCount, value))
            {
                ImportCommand.RaiseCanExecuteChanged();
                OnPropertyChanged(nameof(SelectionSummary));
            }
        }
    }

    public string SelectionSummary => $"Selected {SelectedCount} of {MediaItems.Count}";
    public string PreviewSubtitle => _scanResult is null ? "No card scanned." : $"{ScanCount} items • {FormatHelpers.FormatBytes(ScanTotalBytes)}";

    public void UpdateSettings(AppSettings settings)
    {
        _settings = settings;
        DestinationFolder = settings.DestinationFolder ?? DestinationFolder;
        RememberDestination = settings.RememberDestination;
        OnPropertyChanged(nameof(DestinationFolder));
        OnPropertyChanged(nameof(RememberDestination));
    }

    public async Task HandleDriveInsertedAsync(DetectedDrive drive)
    {
        CurrentDrive = drive;
        StatusText = $"Card detected: {drive}";
        _lastImportSummary = null;
        ClearSelection();
        OnPropertyChanged(nameof(SummaryText));

        await ScanAsync().ConfigureAwait(false);
    }

    public void HandleDriveRemoved(string rootPath)
    {
        if (CurrentDrive?.RootPath.Equals(rootPath, StringComparison.OrdinalIgnoreCase) == true)
        {
            CurrentDrive = null;
            _scanResult = null;
            ClearSelection();
            ScanCount = 0;
            ScanTotalBytes = 0;
            ScanRoot = "";
            StatusText = "Waiting for SD card…";
        }
    }

    private async Task ScanAsync()
    {
        if (CurrentDrive is null)
            return;

        Cancel();
        _cts = new CancellationTokenSource();
        IsBusy = true;
        ProgressPercent = 0;
        ProgressText = "Scanning…";
        CurrentFileText = "";

        try
        {
            var progress = new Progress<ImportProgress>(p =>
            {
                if (p.Phase == "Scanning")
                {
                    CurrentFileText = p.CurrentFileName ?? "";
                    ProgressText = "Scanning…";
                }
            });

            var scan = await _scanner.ScanAsync(
                CurrentDrive.RootPath,
                _settings.Filters,
                _settings.PreferDcimFolder,
                _settings.Scheme.UseCaptureDateWhenPossible,
                _cts.Token,
                progress).ConfigureAwait(true);
            _scanResult = scan;
            ScanCount = scan.Count;
            ScanTotalBytes = scan.TotalSizeBytes;
            ScanRoot = scan.ScannedRoot;
            BuildSelection(scan.Items);
            ProgressText = $"Found {ScanCount} items ({FormatHelpers.FormatBytes(ScanTotalBytes)})";
            CurrentFileText = "";
            StatusText = ScanCount > 0 ? "Ready to import." : "No media found on this card.";
            ImportCommand.RaiseCanExecuteChanged();
        }
        catch (OperationCanceledException)
        {
            StatusText = "Canceled.";
        }
        catch (Exception ex)
        {
            _logger.Error("Scan failed.", ex);
            StatusText = "Scan failed.";
            _dialogService.ShowError("Scan failed", ex.Message);
        }
        finally
        {
            IsBusy = false;
            CancelCommand.RaiseCanExecuteChanged();
        }
    }

    private void BrowseDestination()
    {
        var folder = _dialogService.PickFolder("Choose destination folder", DestinationFolder);
        if (string.IsNullOrWhiteSpace(folder))
            return;

        DestinationFolder = folder;
        OnPropertyChanged(nameof(DestinationFolder));
    }

    private async Task ImportAsync(CancellationToken cancellationToken)
    {
        if (_scanResult is null || CurrentDrive is null)
            return;

        var selectedItems = MediaItems.Where(m => m.IsSelected).Select(m => m.Item).ToList();
        if (selectedItems.Count == 0)
        {
            _dialogService.ShowWarning("No files selected", "Please select at least one file to import.");
            return;
        }

        var destBase = DestinationFolder;
        if (string.IsNullOrWhiteSpace(destBase))
        {
            _dialogService.ShowWarning("Destination required", "Please select a destination folder.");
            return;
        }

        Cancel();
        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        IsBusy = true;
        StatusText = "Importing…";
        ProgressPercent = 0;
        CurrentFileText = "";
        ProgressText = "";

        try
        {
            var progress = new Progress<ImportProgress>(p =>
            {
                if (p.TotalCount > 0)
                {
                    var pct = (int)Math.Round(100.0 * (p.CurrentIndex - 1) / p.TotalCount);
                    ProgressPercent = Math.Clamp(pct, 0, 100);
                    ProgressText = $"{p.Phase}: {p.CurrentIndex}/{p.TotalCount}";
                }

                if (!string.IsNullOrWhiteSpace(p.CurrentFileName))
                    CurrentFileText = p.CurrentFileName;
            });

            var summary = await _importer.ImportAsync(
                selectedItems,
                destBase,
                _settings.Scheme,
                _settings.DuplicateHandling,
                _settings.VerificationMode,
                _cts.Token,
                progress).ConfigureAwait(true);

            _lastImportSummary = summary;
            OnPropertyChanged(nameof(SummaryText));
            ProgressPercent = 100;
            CurrentFileText = "";

            StatusText = summary.ErrorCount == 0 ? "Import completed." : "Import completed with errors.";

            SaveDestinationPreference(destBase);

            var deletable = summary.Files
                .Where(f => f.Status == ImportStatus.Copied && f.Verified)
                .Select(f => f.SourcePath)
                .ToList();

            if (deletable.Count > 0 && _dialogService.ConfirmDeleteOriginals(CurrentDrive, deletable.Count))
            {
                var confirmText = $"This will remove {deletable.Count} files from {CurrentDrive.DriveLetter}.{Environment.NewLine}{Environment.NewLine}Continue?";
                if (_dialogService.Confirm("Delete originals", confirmText))
                {
                    StatusText = "Deleting originals…";
                    var (deleted, errors) = await _deleter.DeleteFilesAsync(deletable, recycleBinPreferred: true, _cts.Token).ConfigureAwait(true);
                    if (errors.Count == 0)
                    {
                        _dialogService.ShowInfo("Deleted", $"Deleted {deleted} original files.");
                    }
                    else
                    {
                        _dialogService.ShowWarning("Deleted with errors", $"Deleted {deleted} files, but some could not be deleted.{Environment.NewLine}{Environment.NewLine}See log for details.");
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            StatusText = "Canceled.";
        }
        catch (Exception ex)
        {
            _logger.Error("Import failed.", ex);
            StatusText = "Import failed.";
            _dialogService.ShowError("Import failed", ex.Message);
        }
        finally
        {
            IsBusy = false;
            ImportCommand.RaiseCanExecuteChanged();
            CancelCommand.RaiseCanExecuteChanged();
        }
    }

    private void SaveDestinationPreference(string destBase)
    {
        _settings.DestinationFolder = RememberDestination ? destBase : null;
        _settings.RememberDestination = RememberDestination;
        try
        {
            _settingsService.Save(_settings);
        }
        catch (Exception ex)
        {
            _logger.Error("Failed to save destination preference.", ex);
        }
    }

    private void Cancel()
    {
        try { _cts?.Cancel(); }
        catch { }
    }

    private void OpenSettings()
    {
        RequestOpenSettings?.Invoke(this, EventArgs.Empty);
    }

    private void BuildSelection(IReadOnlyList<MediaItem> items)
    {
        foreach (var vm in _mediaItems)
            vm.PropertyChanged -= MediaItem_PropertyChanged;

        _mediaItems.Clear();
        foreach (var item in items)
        {
            var vm = new MediaItemViewModel(item);
            vm.PropertyChanged += MediaItem_PropertyChanged;
            _mediaItems.Add(vm);
        }
        SelectedCount = _mediaItems.Count(m => m.IsSelected);
        OnPropertyChanged(nameof(SelectionSummary));
        OnPropertyChanged(nameof(PreviewSubtitle));
        SelectAllCommand.RaiseCanExecuteChanged();
        SelectNoneCommand.RaiseCanExecuteChanged();
    }

    private void ClearSelection()
    {
        foreach (var vm in _mediaItems)
            vm.PropertyChanged -= MediaItem_PropertyChanged;
        _mediaItems.Clear();
        SelectedCount = 0;
        OnPropertyChanged(nameof(SelectionSummary));
        OnPropertyChanged(nameof(PreviewSubtitle));
        SelectAllCommand.RaiseCanExecuteChanged();
        SelectNoneCommand.RaiseCanExecuteChanged();
    }

    private void MediaItem_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MediaItemViewModel.IsSelected))
            SelectedCount = _mediaItems.Count(m => m.IsSelected);
    }

    private void SelectAll()
    {
        foreach (var vm in _mediaItems)
            vm.IsSelected = true;
        SelectedCount = _mediaItems.Count;
    }

    private void SelectNone()
    {
        foreach (var vm in _mediaItems)
            vm.IsSelected = false;
        SelectedCount = 0;
    }

    private void ViewLog()
    {
        try
        {
            var psi = new ProcessStartInfo(_logger.CurrentLogPath) { UseShellExecute = true };
            Process.Start(psi);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError("Unable to open log", ex.Message);
        }
    }

    private void CopySummary()
    {
        if (_lastImportSummary is null)
            return;

        var text =
            $"PhotoCardImporter summary{Environment.NewLine}" +
            $"Copied: {_lastImportSummary.CopiedCount}{Environment.NewLine}" +
            $"Skipped (duplicates): {_lastImportSummary.SkippedCount}{Environment.NewLine}" +
            $"Errors: {_lastImportSummary.ErrorCount}{Environment.NewLine}" +
            $"Verified: {_lastImportSummary.VerifiedCount}{Environment.NewLine}" +
            $"Log: {_logger.CurrentLogPath}";

        try
        {
            System.Windows.Clipboard.SetText(text);
            _dialogService.ShowInfo("Copied", "Summary copied to clipboard.");
        }
        catch (Exception ex)
        {
            _dialogService.ShowError("Clipboard failed", ex.Message);
        }
    }
}
