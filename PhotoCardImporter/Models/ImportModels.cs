using System;
using System.Collections.Generic;
using System.Linq;

namespace PhotoCardImporter.Models;

public enum ImportStatus
{
    Copied = 0,
    SkippedDuplicate = 1,
    Error = 2
}

public sealed class ImportFileResult
{
    public required string SourcePath { get; init; }
    public string? DestinationPath { get; init; }
    public required ImportStatus Status { get; init; }
    public bool Verified { get; init; }
    public string? Error { get; init; }
}

public sealed class ImportSummary
{
    public required IReadOnlyList<ImportFileResult> Files { get; init; }

    public int CopiedCount => Files.Count(f => f.Status == ImportStatus.Copied);
    public int SkippedCount => Files.Count(f => f.Status == ImportStatus.SkippedDuplicate);
    public int ErrorCount => Files.Count(f => f.Status == ImportStatus.Error);
    public int VerifiedCount => Files.Count(f => f.Status == ImportStatus.Copied && f.Verified);
}

public sealed class ImportProgress
{
    public int CurrentIndex { get; init; }
    public int TotalCount { get; init; }
    public string? CurrentFileName { get; init; }
    public long BytesCopiedOverall { get; init; }
    public long TotalBytesOverall { get; init; }
    public string? Phase { get; init; }
}
