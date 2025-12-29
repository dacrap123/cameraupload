using System;
using System.IO;
using System.Text;

namespace PhotoCardImporter.Services;

public sealed class FileLogger : ILogger
{
    private readonly object _gate = new();

    public string CurrentLogPath { get; }

    public FileLogger()
    {
        Directory.CreateDirectory(AppPaths.LogsFolder);
        CurrentLogPath = Path.Combine(AppPaths.LogsFolder, $"{DateTime.Now:yyyy-MM-dd}.log");
    }

    public void Info(string message) => Write("INFO", message);
    public void Warn(string message) => Write("WARN", message);
    public void Error(string message, Exception? ex = null)
        => Write("ERROR", ex is null ? message : $"{message}{Environment.NewLine}{ex}");

    private void Write(string level, string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}";
        lock (_gate)
        {
            File.AppendAllText(CurrentLogPath, line, Encoding.UTF8);
        }
    }
}
