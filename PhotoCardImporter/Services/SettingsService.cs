using System;
using System.IO;
using System.Text.Json;
using Microsoft.Win32;
using PhotoCardImporter.Models;

namespace PhotoCardImporter.Services;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly ILogger _logger;

    public SettingsService(ILogger logger)
    {
        _logger = logger;
    }

    public AppSettings Load()
    {
        try
        {
            Directory.CreateDirectory(AppPaths.AppDataRoot);

            if (!File.Exists(AppPaths.SettingsFilePath))
                return Normalize(new AppSettings());

            var json = File.ReadAllText(AppPaths.SettingsFilePath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            return Normalize(settings);
        }
        catch (Exception ex)
        {
            _logger.Error("Failed to load settings; using defaults.", ex);
            return Normalize(new AppSettings());
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(AppPaths.AppDataRoot);
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(AppPaths.SettingsFilePath, json);
    }

    public bool GetRunAtStartup()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: false);
        var value = key?.GetValue("PhotoCardImporter") as string;
        return !string.IsNullOrWhiteSpace(value);
    }

    public void SetRunAtStartup(bool enabled, string executablePath)
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: true)
            ?? Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");

        if (enabled)
            key.SetValue("PhotoCardImporter", $"\"{executablePath}\"");
        else
            key.DeleteValue("PhotoCardImporter", throwOnMissingValue: false);
    }

    private static AppSettings Normalize(AppSettings settings)
    {
        settings.Filters ??= new MediaFilters();
        settings.Scheme ??= new FolderScheme();

        // System.Text.Json does not preserve HashSet comparers on deserialize, so
        // rehydrate with OrdinalIgnoreCase to correctly match extensions like ".CR2".
        var defaults = new MediaFilters();
        settings.Filters.PhotoExtensions = NormalizeExtensions(settings.Filters.PhotoExtensions, defaults.PhotoExtensions);
        settings.Filters.VideoExtensions = NormalizeExtensions(settings.Filters.VideoExtensions, defaults.VideoExtensions);

        if (string.IsNullOrWhiteSpace(settings.Scheme.YearFolderFormat))
            settings.Scheme.YearFolderFormat = "yyyy";
        if (string.IsNullOrWhiteSpace(settings.Scheme.DayFolderFormat))
            settings.Scheme.DayFolderFormat = "yyyy-MM-dd";

        settings.DebounceMs = Math.Clamp(settings.DebounceMs, 250, 30_000);

        return settings;
    }

    private static HashSet<string> NormalizeExtensions(HashSet<string>? extensions, HashSet<string> defaults)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (extensions is null || extensions.Count == 0)
        {
            foreach (var d in defaults)
                set.Add(NormalizeExtension(d));
            return set;
        }

        foreach (var ext in extensions)
        {
            var norm = NormalizeExtension(ext);
            if (!string.IsNullOrWhiteSpace(norm))
                set.Add(norm);
        }

        return set.Count == 0 ? new HashSet<string>(defaults, StringComparer.OrdinalIgnoreCase) : set;
    }

    private static string NormalizeExtension(string? ext)
    {
        if (string.IsNullOrWhiteSpace(ext))
            return "";
        var e = ext.Trim();
        return e.StartsWith('.') ? e : "." + e;
    }
}
