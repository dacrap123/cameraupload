using System;
using System.Collections.Generic;

namespace PhotoCardImporter.Models;

public sealed class ScanResult
{
    public required string ScannedRoot { get; init; }
    public required IReadOnlyList<MediaItem> Items { get; init; }
    public required long TotalSizeBytes { get; init; }
    public int Count => Items.Count;
}
