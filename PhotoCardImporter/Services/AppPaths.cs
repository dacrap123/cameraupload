using System;
using System.IO;

namespace PhotoCardImporter.Services;

public static class AppPaths
{
    public static string AppDataRoot =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PhotoCardImporter");

    public static string SettingsFilePath => Path.Combine(AppDataRoot, "settings.json");

    public static string LogsFolder => Path.Combine(AppDataRoot, "Logs");
}
