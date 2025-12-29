using System;
using System.IO;

namespace PhotoCardImporter.Utilities;

public static class PathHelpers
{
    public static string GetCollisionSafePath(string directory, string fileName)
    {
        var baseName = Path.GetFileNameWithoutExtension(fileName);
        var ext = Path.GetExtension(fileName);
        var candidate = Path.Combine(directory, $"{baseName}{ext}");

        if (!File.Exists(candidate))
            return candidate;

        for (var i = 1; i < 10_000; i++)
        {
            candidate = Path.Combine(directory, $"{baseName} ({i}){ext}");
            if (!File.Exists(candidate))
                return candidate;
        }

        throw new IOException($"Could not find a collision-safe filename for '{fileName}'.");
    }

    public static string NormalizeDriveRoot(string rootPath)
        => rootPath.EndsWith(Path.DirectorySeparatorChar) ? rootPath : rootPath + Path.DirectorySeparatorChar;
}
