using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PhotoCardImporter.Models;
using PhotoCardImporter.Utilities;

namespace PhotoCardImporter.Services;

public sealed class ImportService
{
    private readonly ILogger _logger;

    public ImportService(ILogger logger)
    {
        _logger = logger;
    }

    public async Task<ImportSummary> ImportAsync(
        IReadOnlyList<MediaItem> items,
        string destinationBaseFolder,
        FolderScheme scheme,
        DuplicateHandling duplicateHandling,
        VerificationMode verificationMode,
        CancellationToken cancellationToken,
        IProgress<ImportProgress>? progress = null)
    {
        if (items.Count == 0)
            return new ImportSummary { Files = Array.Empty<ImportFileResult>() };

        Directory.CreateDirectory(destinationBaseFolder);

        var totalBytes = items.Sum(i => i.SizeBytes);
        long bytesCopied = 0;

        var results = new List<ImportFileResult>(items.Count);
        var duplicateIndexByFolder = new Dictionary<string, Dictionary<long, List<string>>>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < items.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var item = items[i];
            var fileName = Path.GetFileName(item.SourcePath);

            progress?.Report(new ImportProgress
            {
                Phase = "Copying",
                CurrentIndex = i + 1,
                TotalCount = items.Count,
                CurrentFileName = fileName,
                BytesCopiedOverall = bytesCopied,
                TotalBytesOverall = totalBytes
            });

            try
            {
                var destFolder = GetDestinationFolder(destinationBaseFolder, item.CaptureDate, scheme);
                Directory.CreateDirectory(destFolder);

                var isDuplicate = duplicateHandling == DuplicateHandling.SkipIfSameSizeAndHashExists &&
                                  await IsDuplicateAsync(destFolder, item.SourcePath, item.SizeBytes, duplicateIndexByFolder, cancellationToken).ConfigureAwait(false);

                if (isDuplicate)
                {
                    results.Add(new ImportFileResult
                    {
                        SourcePath = item.SourcePath,
                        DestinationPath = null,
                        Status = ImportStatus.SkippedDuplicate,
                        Verified = false,
                        Error = null
                    });
                    continue;
                }

                var targetPath = PathHelpers.GetCollisionSafePath(destFolder, fileName);
                await CopyFileAsync(item.SourcePath, targetPath, cancellationToken).ConfigureAwait(false);
                bytesCopied += item.SizeBytes;

                var verified = await VerifyAsync(item.SourcePath, targetPath, verificationMode, cancellationToken).ConfigureAwait(false);
                if (!verified)
                {
                    results.Add(new ImportFileResult
                    {
                        SourcePath = item.SourcePath,
                        DestinationPath = targetPath,
                        Status = ImportStatus.Error,
                        Verified = false,
                        Error = "Verification failed (size/hash mismatch)."
                    });
                    continue;
                }

                results.Add(new ImportFileResult
                {
                    SourcePath = item.SourcePath,
                    DestinationPath = targetPath,
                    Status = ImportStatus.Copied,
                    Verified = true,
                    Error = null
                });
            }
            catch (Exception ex)
            {
                _logger.Error($"Copy failed for '{item.SourcePath}'.", ex);
                results.Add(new ImportFileResult
                {
                    SourcePath = item.SourcePath,
                    DestinationPath = null,
                    Status = ImportStatus.Error,
                    Verified = false,
                    Error = ex.Message
                });
            }
        }

        return new ImportSummary { Files = results };
    }

    private static string GetDestinationFolder(string baseFolder, DateTime captureDate, FolderScheme scheme)
    {
        var year = captureDate.ToString(scheme.YearFolderFormat);
        var day = captureDate.ToString(scheme.DayFolderFormat);
        return Path.Combine(baseFolder, year, day);
    }

    private static async Task CopyFileAsync(string sourcePath, string destinationPath, CancellationToken cancellationToken)
    {
        const int bufferSize = 1024 * 1024;
        await using var source = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize, useAsync: true);
        await using var dest = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize, useAsync: true);
        await source.CopyToAsync(dest, bufferSize, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<bool> VerifyAsync(string sourcePath, string destinationPath, VerificationMode mode, CancellationToken cancellationToken)
    {
        try
        {
            var srcInfo = new FileInfo(sourcePath);
            var dstInfo = new FileInfo(destinationPath);
            if (srcInfo.Length != dstInfo.Length)
                return false;

            if (mode == VerificationMode.SizeOnly)
                return true;

            var srcHash = await FileHash.Sha256HexAsync(sourcePath, cancellationToken).ConfigureAwait(false);
            var dstHash = await FileHash.Sha256HexAsync(destinationPath, cancellationToken).ConfigureAwait(false);
            return srcHash.Equals(dstHash, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static async Task<bool> IsDuplicateAsync(
        string destinationFolder,
        string sourcePath,
        long sourceSize,
        Dictionary<string, Dictionary<long, List<string>>> duplicateIndexByFolder,
        CancellationToken cancellationToken)
    {
        if (!duplicateIndexByFolder.TryGetValue(destinationFolder, out var index))
        {
            index = BuildSizeIndex(destinationFolder);
            duplicateIndexByFolder[destinationFolder] = index;
        }

        if (!index.TryGetValue(sourceSize, out var candidates) || candidates.Count == 0)
            return false;

        var srcHash = await FileHash.Sha256HexAsync(sourcePath, cancellationToken).ConfigureAwait(false);
        foreach (var candidate in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var candHash = await FileHash.Sha256HexAsync(candidate, cancellationToken).ConfigureAwait(false);
            if (srcHash.Equals(candHash, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static Dictionary<long, List<string>> BuildSizeIndex(string destinationFolder)
    {
        var index = new Dictionary<long, List<string>>();
        if (!Directory.Exists(destinationFolder))
            return index;

        foreach (var file in Directory.EnumerateFiles(destinationFolder))
        {
            try
            {
                var fi = new FileInfo(file);
                if (!index.TryGetValue(fi.Length, out var list))
                {
                    list = new List<string>();
                    index[fi.Length] = list;
                }
                list.Add(file);
            }
            catch
            {
            }
        }

        return index;
    }
}
