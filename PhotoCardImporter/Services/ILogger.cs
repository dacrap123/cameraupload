using System;

namespace PhotoCardImporter.Services;

public interface ILogger
{
    string CurrentLogPath { get; }
    void Info(string message);
    void Warn(string message);
    void Error(string message, Exception? ex = null);
}
