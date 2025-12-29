using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using PhotoCardImporter.Core;
using PhotoCardImporter.Models;
using PhotoCardImporter.Services;

namespace PhotoCardImporter.ViewModels;

public sealed class SettingsViewModel : ObservableObject
{
    private readonly ILogger _logger;
    private readonly SettingsService _settingsService;
    private readonly IDialogService _dialogService;
    private readonly string _exePath;

    private AppSettings _settings;

    public SettingsViewModel(ILogger logger, SettingsService settingsService, IDialogService dialogService, AppSettings settings, string exePath)
    {
        _logger = logger;
        _settingsService = settingsService;
        _dialogService = dialogService;
        _settings = settings;
        _exePath = exePath;

        BrowseDestinationCommand = new RelayCommand(BrowseDestination);
        SaveCommand = new RelayCommand(Save);
        OpenConfigFolderCommand = new RelayCommand(OpenConfigFolder);
    }

    public event EventHandler? RequestClose;
    public event EventHandler<AppSettings>? SettingsSaved;

    public RelayCommand BrowseDestinationCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand OpenConfigFolderCommand { get; }

    public string DestinationFolder
    {
        get => _settings.DestinationFolder ?? "";
        set
        {
            _settings.DestinationFolder = value;
            OnPropertyChanged();
        }
    }

    public bool RememberDestination
    {
        get => _settings.RememberDestination;
        set
        {
            _settings.RememberDestination = value;
            OnPropertyChanged();
        }
    }

    public bool PreferDcimFolder
    {
        get => _settings.PreferDcimFolder;
        set
        {
            _settings.PreferDcimFolder = value;
            OnPropertyChanged();
        }
    }

    public InsertAction OnInsertAction
    {
        get => _settings.OnInsertAction;
        set
        {
            _settings.OnInsertAction = value;
            OnPropertyChanged();
        }
    }

    public DuplicateHandling DuplicateHandling
    {
        get => _settings.DuplicateHandling;
        set
        {
            _settings.DuplicateHandling = value;
            OnPropertyChanged();
        }
    }

    public VerificationMode VerificationMode
    {
        get => _settings.VerificationMode;
        set
        {
            _settings.VerificationMode = value;
            OnPropertyChanged();
        }
    }

    public bool RunAtStartup
    {
        get => _settings.RunAtStartup;
        set
        {
            _settings.RunAtStartup = value;
            OnPropertyChanged();
        }
    }

    public bool UseCaptureDateWhenPossible
    {
        get => _settings.Scheme.UseCaptureDateWhenPossible;
        set
        {
            _settings.Scheme.UseCaptureDateWhenPossible = value;
            OnPropertyChanged();
        }
    }

    public string YearFolderFormat
    {
        get => _settings.Scheme.YearFolderFormat;
        set
        {
            _settings.Scheme.YearFolderFormat = string.IsNullOrWhiteSpace(value) ? "yyyy" : value.Trim();
            OnPropertyChanged();
        }
    }

    public string DayFolderFormat
    {
        get => _settings.Scheme.DayFolderFormat;
        set
        {
            _settings.Scheme.DayFolderFormat = string.IsNullOrWhiteSpace(value) ? "yyyy-MM-dd" : value.Trim();
            OnPropertyChanged();
        }
    }

    public int DebounceMs
    {
        get => _settings.DebounceMs;
        set
        {
            _settings.DebounceMs = Math.Clamp(value, 250, 30_000);
            OnPropertyChanged();
        }
    }

    public bool IncludePhotos
    {
        get => _settings.Filters.IncludePhotos;
        set
        {
            _settings.Filters.IncludePhotos = value;
            OnPropertyChanged();
        }
    }

    public bool IncludeVideos
    {
        get => _settings.Filters.IncludeVideos;
        set
        {
            _settings.Filters.IncludeVideos = value;
            OnPropertyChanged();
        }
    }

    public string PhotoExtensions
    {
        get => string.Join("; ", _settings.Filters.PhotoExtensions.OrderBy(s => s));
        set
        {
            _settings.Filters.PhotoExtensions = ParseExtensions(value);
            OnPropertyChanged();
        }
    }

    public string VideoExtensions
    {
        get => string.Join("; ", _settings.Filters.VideoExtensions.OrderBy(s => s));
        set
        {
            _settings.Filters.VideoExtensions = ParseExtensions(value);
            OnPropertyChanged();
        }
    }

    private void BrowseDestination()
    {
        var folder = _dialogService.PickFolder("Choose default destination folder", DestinationFolder);
        if (string.IsNullOrWhiteSpace(folder))
            return;
        DestinationFolder = folder;
    }

    private void Save()
    {
        try
        {
            _settingsService.Save(_settings);
            _settingsService.SetRunAtStartup(_settings.RunAtStartup, _exePath);
            SettingsSaved?.Invoke(this, _settings);
            RequestClose?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _logger.Error("Failed to save settings.", ex);
            _dialogService.ShowError("Save failed", ex.Message);
        }
    }

    private void OpenConfigFolder()
    {
        try
        {
            var folder = AppPaths.AppDataRoot;
            var psi = new ProcessStartInfo(folder) { UseShellExecute = true };
            Process.Start(psi);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError("Unable to open folder", ex.Message);
        }
    }

    private static HashSet<string> ParseExtensions(string input)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in input.Split([';', ',', ' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var ext = part.StartsWith('.') ? part : "." + part;
            set.Add(ext);
        }
        return set;
    }
}
