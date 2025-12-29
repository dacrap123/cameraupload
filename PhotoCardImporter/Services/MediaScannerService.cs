using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using PhotoCardImporter.Models;
using PhotoCardImporter.Utilities;

namespace PhotoCardImporter.Services;

public sealed class MediaScannerService
{
    private readonly ILogger _logger;

    public MediaScannerService(ILogger logger)
    {
        _logger = logger;
    }

    public Task<ScanResult> ScanAsync(
        string driveRoot,
        MediaFilters filters,
        bool preferDcimFolder,
        bool useCaptureDateWhenPossible,
        CancellationToken cancellationToken,
        IProgress<ImportProgress>? progress = null)
    {
        return Task.Run(() =>
        {
            var root = PathHelpers.NormalizeDriveRoot(driveRoot);
            var dcim = Path.Combine(root, "DCIM");
            var scanRoot = preferDcimFolder && Directory.Exists(dcim) ? dcim : root;

            _logger.Info($"Scanning media under: {scanRoot}");

            var items = new List<MediaItem>(capacity: 1024);
            long total = 0;
            var count = 0;

            foreach (var file in EnumerateFilesSafe(scanRoot, cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var ext = Path.GetExtension(file);
                var isPhoto = filters.IncludePhotos && filters.PhotoExtensions.Contains(ext);
                var isVideo = filters.IncludeVideos && filters.VideoExtensions.Contains(ext);
                if (!isPhoto && !isVideo)
                    continue;

                long size;
                try
                {
                    size = new FileInfo(file).Length;
                }
                catch
                {
                    continue;
                }

                var captureDate = useCaptureDateWhenPossible
                    ? CaptureDateReader.GetBestEffortCaptureDate(file)
                    : SafeGetLastWriteTime(file);
                items.Add(new MediaItem
                {
                    SourcePath = file,
                    SizeBytes = size,
                    CaptureDate = captureDate,
                    Kind = isPhoto ? MediaKind.Photo : MediaKind.Video
                });

                total += size;
                count++;

                if (count % 50 == 0)
                {
                    progress?.Report(new ImportProgress
                    {
                        Phase = "Scanning",
                        CurrentFileName = Path.GetFileName(file),
                        CurrentIndex = count,
                        TotalCount = 0,
                        BytesCopiedOverall = 0,
                        TotalBytesOverall = total
                    });
                }
            }

            return new ScanResult
            {
                ScannedRoot = scanRoot,
                Items = items,
                TotalSizeBytes = total
            };
        }, cancellationToken);
    }

    private static DateTime SafeGetLastWriteTime(string path)
    {
        try { return File.GetLastWriteTime(path); }
        catch { return DateTime.Now; }
    }

    private IEnumerable<string> EnumerateFilesSafe(string root, CancellationToken cancellationToken)
    {
        var dirs = new Stack<string>();
        dirs.Push(root);

        while (dirs.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var current = dirs.Pop();

            IEnumerable<string>? subDirs = null;
            try { subDirs = Directory.EnumerateDirectories(current); }
            catch { }

            if (subDirs is not null)
            {
                foreach (var d in subDirs)
                    dirs.Push(d);
            }

            IEnumerable<string>? files = null;
            try { files = Directory.EnumerateFiles(current); }
            catch { }

            if (files is null)
                continue;

            foreach (var f in files)
                yield return f;
        }
    }
}
