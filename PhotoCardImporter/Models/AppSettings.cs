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
