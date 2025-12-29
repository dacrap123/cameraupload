using System;
using System.Collections.Generic;

namespace PhotoCardImporter.Models;

public enum InsertAction
{
    OpenWindow = 0,
    TrayBalloonOnly = 1
}

public enum DuplicateHandling
{
    AlwaysCopyWithRename = 0,
    SkipIfSameSizeAndHashExists = 1
}

public enum VerificationMode
{
    SizeOnly = 0,
    SizeAndHash = 1
}

public sealed class AppSettings
{
    public string? DestinationFolder { get; set; }
    public bool RememberDestination { get; set; } = true;

    public InsertAction OnInsertAction { get; set; } = InsertAction.OpenWindow;

    public DuplicateHandling DuplicateHandling { get; set; } = DuplicateHandling.SkipIfSameSizeAndHashExists;
    public VerificationMode VerificationMode { get; set; } = VerificationMode.SizeOnly;

    public MediaFilters Filters { get; set; } = new();

    public FolderScheme Scheme { get; set; } = new();

    public bool RunAtStartup { get; set; } = false;
    public bool PreferDcimFolder { get; set; } = true;

    public int DebounceMs { get; set; } = 2000;

    public UpdateSettings Updates { get; set; } = new();
}

public sealed class UpdateSettings
{
    // When a card is inserted, check GitHub for a newer release and prompt if available.
    public bool CheckOnInsert { get; set; } = true;

    // Throttle checks so we don't hit GitHub on every insert.
    public int MinHoursBetweenChecks { get; set; } = 12;

    // Persisted timestamp of the last check.
    public DateTimeOffset? LastCheckedUtc { get; set; }

    // If user chooses "skip this version", store it here.
    public string? SkippedVersion { get; set; }
}

public sealed class FolderScheme
{
    public bool UseCaptureDateWhenPossible { get; set; } = true;
    public string YearFolderFormat { get; set; } = "yyyy";
    public string DayFolderFormat { get; set; } = "yyyy-MM-dd";
}

public sealed class MediaFilters
{
    public HashSet<string> PhotoExtensions { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".heic", ".tif", ".tiff", ".raw", ".cr2", ".nef", ".arw", ".dng"
    };

    public HashSet<string> VideoExtensions { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mov", ".avi", ".m4v"
    };

    public bool IncludePhotos { get; set; } = true;
    public bool IncludeVideos { get; set; } = true;
}
