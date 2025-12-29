using System;
using System.IO;
using System.Text.Json;
using System.Windows;
using PhotoCardImporter.Models;
using PhotoCardImporter.Services;
using PhotoCardImporter.ViewModels;
using PhotoCardImporter.Views;

namespace PhotoCardImporter;

public partial class App : System.Windows.Application
{
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };
    private bool _hideBalloonShown;

    private ILogger? _logger;
    private SettingsService? _settingsService;
    private IDialogService? _dialogService;
    private DriveWatcherService? _driveWatcher;
    private TrayIconService? _tray;
    private UpdateService? _updates;

    private AppSettings? _settings;
    private MainViewModel? _mainVm;
    private MainWindow? _mainWindow;

    private SettingsWindow? _settingsWindow;

    private void App_Startup(object sender, StartupEventArgs e)
    {
        _logger = new FileLogger();
        _settingsService = new SettingsService(_logger);
        _dialogService = new DialogService();

        _settings = _settingsService.Load();
        _settings.RunAtStartup = _settingsService.GetRunAtStartup();

        var scanner = new MediaScannerService(_logger);
        var importer = new ImportService(_logger);
        var deleter = new DeleteService(_logger);
        _updates = new UpdateService(_logger);

        _mainVm = new MainViewModel(_logger, _settingsService, _dialogService, scanner, importer, deleter, _settings);
        _mainWindow = new MainWindow { DataContext = _mainVm };
        _mainWindow.Closing += MainWindow_Closing;

        _tray = new TrayIconService(
            _logger,
            onOpen: () => Dispatcher.Invoke(ShowMainWindow),
            onSettings: () => Dispatcher.Invoke(ShowSettings),
            onExit: () => Dispatcher.Invoke(ExitApp));

        _driveWatcher = new DriveWatcherService(_logger)
        {
            DebounceMs = _settings.DebounceMs
        };

        _driveWatcher.DriveInserted += async (_, drive) =>
        {
            try
            {
                if (_mainVm is not null)
                {
                    var scanTask = await Dispatcher.InvokeAsync(() => _mainVm.HandleDriveInsertedAsync(drive));
                    await scanTask;
                }

                await Dispatcher.InvokeAsync(() =>
                {
                    if (_settings?.OnInsertAction == InsertAction.OpenWindow)
                        ShowMainWindow();
                    else
                        _tray?.ShowBalloon("Card detected", $"{drive.DriveLetter} {drive.VolumeLabel}".Trim());
                });

                // Update check (throttled) on insert.
                _ = Task.Run(() => CheckForUpdatesOnInsertAsync(), CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.Error("Failed to handle drive insertion.", ex);
            }
        };

        _driveWatcher.DriveRemoved += (_, root) =>
        {
            Dispatcher.Invoke(() => _mainVm?.HandleDriveRemoved(root));
        };

        _driveWatcher.Start();

        // Start in tray after initial setup; open the window on first run.
        var firstRun = !File.Exists(AppPaths.SettingsFilePath);
        if (firstRun)
            ShowMainWindow();
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // Keep running in tray.
        e.Cancel = true;
        _mainWindow?.Hide();
        if (!_hideBalloonShown)
        {
            _hideBalloonShown = true;
            _tray?.ShowBalloon("Photo Card Importer", "Still running in the tray.");
        }
    }

    public void ShowMainWindow()
    {
        if (_mainWindow is null)
            return;

        if (!_mainWindow.IsVisible)
            _mainWindow.Show();

        if (_mainWindow.WindowState == WindowState.Minimized)
            _mainWindow.WindowState = WindowState.Normal;

        _mainWindow.Activate();
        _mainWindow.Topmost = true;
        _mainWindow.Topmost = false;
        _mainWindow.Focus();
    }

    public void ShowSettings()
    {
        if (_logger is null || _settingsService is null || _dialogService is null || _settings is null)
            return;

        if (_settingsWindow is not null)
        {
            _settingsWindow.Activate();
            return;
        }

        var clone = CloneSettings(_settings);
        var exePath = Environment.ProcessPath ?? "";
        var vm = new SettingsViewModel(_logger, _settingsService, _dialogService, clone, exePath);
        vm.SettingsSaved += (_, saved) =>
        {
            _settings = saved;
            _mainVm?.UpdateSettings(saved);
            if (_driveWatcher is not null)
                _driveWatcher.DebounceMs = saved.DebounceMs;
        };

        _settingsWindow = new SettingsWindow
        {
            Owner = _mainWindow,
            DataContext = vm
        };
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
    }


    private AppSettings CloneSettings(AppSettings settings)
    {
        var json = JsonSerializer.Serialize(settings, _jsonOptions);
        return JsonSerializer.Deserialize<AppSettings>(json, _jsonOptions) ?? new AppSettings();
    }

    private void ExitApp()
    {
        try
        {
            _driveWatcher?.Dispose();
            _tray?.Dispose();
        }
        catch
        {
        }

        Shutdown();
    }

    private void App_Exit(object sender, ExitEventArgs e)
    {
        try { _driveWatcher?.Dispose(); } catch { }
        try { _tray?.Dispose(); } catch { }
    }

    private async Task CheckForUpdatesOnInsertAsync()
    {
        if (_logger is null || _settingsService is null || _dialogService is null || _updates is null || _settings is null)
            return;

        if (!_settings.Updates.CheckOnInsert)
            return;

        var now = DateTimeOffset.UtcNow;
        var last = _settings.Updates.LastCheckedUtc;
        if (last.HasValue && (now - last.Value).TotalHours < _settings.Updates.MinHoursBetweenChecks)
            return;

        _settings.Updates.LastCheckedUtc = now;
        try { _settingsService.Save(_settings); } catch { }

        var info = await _updates.CheckGitHubLatestReleaseAsync("dacrap123", "cameraupload", CancellationToken.None).ConfigureAwait(false);
        if (info is null)
            return;

        var current = _updates.GetCurrentVersion();
        if (info.Version <= current)
            return;

        if (!string.IsNullOrWhiteSpace(_settings.Updates.SkippedVersion) &&
            string.Equals(_settings.Updates.SkippedVersion, info.Tag, StringComparison.OrdinalIgnoreCase))
            return;

        await Dispatcher.InvokeAsync(async () =>
        {
            var msg =
                $"A new version is available: {info.Tag}{Environment.NewLine}" +
                $"You have: v{current}{Environment.NewLine}{Environment.NewLine}" +
                $"Do you want to download and install the update now?";

            var yes = _dialogService.Confirm("Update available", msg);
            if (!yes)
                return;

            try
            {
                _tray?.ShowBalloon("Photo Card Importer", "Downloading update…");
                var path = await _updates.DownloadAsync(info.DownloadUrl, info.AssetName, CancellationToken.None).ConfigureAwait(false);
                _updates.LaunchInstallerAndExit(path);
                ExitApp();
            }
            catch (Exception ex)
            {
                _logger.Error("Update download/launch failed.", ex);
                _dialogService.ShowError("Update failed", ex.Message);
            }
        });
    }
}
