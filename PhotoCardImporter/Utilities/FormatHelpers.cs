using System;
using System.Globalization;

namespace PhotoCardImporter.Utilities;

public static class FormatHelpers
{
    public static string FormatBytes(long bytes)
    {
        string[] suffix = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        var i = 0;
        while (value >= 1024 && i < suffix.Length - 1)
        {
            value /= 1024;
            i++;
        }

        return string.Format(CultureInfo.InvariantCulture, "{0:0.##} {1}", value, suffix[i]);
    }
}
