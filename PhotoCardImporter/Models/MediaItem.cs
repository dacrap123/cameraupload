using System;

namespace PhotoCardImporter.Models;

public enum MediaKind
{
    Photo = 0,
    Video = 1
}

public sealed class MediaItem
{
    public required string SourcePath { get; init; }
    public required long SizeBytes { get; init; }
    public required DateTime CaptureDate { get; init; }
    public required MediaKind Kind { get; init; }
}
