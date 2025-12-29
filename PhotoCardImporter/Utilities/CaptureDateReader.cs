using System;
using System.Globalization;
using System.IO;
using System.Windows.Media.Imaging;

namespace PhotoCardImporter.Utilities;

public static class CaptureDateReader
{
    public static DateTime GetBestEffortCaptureDate(string filePath)
    {
        if (TryGetPhotoDateTaken(filePath, out var taken))
            return taken;

        try
        {
            return File.GetLastWriteTime(filePath);
        }
        catch
        {
            return DateTime.Now;
        }
    }

    private static bool TryGetPhotoDateTaken(string filePath, out DateTime dateTaken)
    {
        dateTaken = default;
        var ext = Path.GetExtension(filePath);
        if (!ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase) &&
            !ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase) &&
            !ext.Equals(".tif", StringComparison.OrdinalIgnoreCase) &&
            !ext.Equals(".tiff", StringComparison.OrdinalIgnoreCase))
            return false;

        try
        {
            using var stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            if (decoder.Frames.Count == 0)
                return false;

            if (decoder.Frames[0].Metadata is not BitmapMetadata metadata)
                return false;

            var dateTakenRaw = metadata.DateTaken;
            if (string.IsNullOrWhiteSpace(dateTakenRaw))
                return false;

            // Many cameras store "YYYY:MM:DD HH:MM:SS"
            if (DateTime.TryParse(dateTakenRaw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var parsed))
            {
                dateTaken = parsed;
                return true;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }
}
