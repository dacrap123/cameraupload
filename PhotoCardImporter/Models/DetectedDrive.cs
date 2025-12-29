using System;

namespace PhotoCardImporter.Models;

public sealed class DetectedDrive
{
    public required string RootPath { get; init; }
    public required string DriveLetter { get; init; }
    public string? VolumeLabel { get; init; }
    public bool IsRemovable { get; init; }
    public bool HasDcimFolder { get; init; }

    public override string ToString()
        => $"{DriveLetter} ({(string.IsNullOrWhiteSpace(VolumeLabel) ? "No label" : VolumeLabel)})";
}
