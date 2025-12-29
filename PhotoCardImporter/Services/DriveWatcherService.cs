using System;
using System.Collections.Concurrent;
using System.IO;
using System.Management;
using PhotoCardImporter.Models;
using PhotoCardImporter.Utilities;

namespace PhotoCardImporter.Services;

public sealed class DriveWatcherService : IDisposable
{
    private readonly ILogger _logger;
    private readonly ConcurrentDictionary<string, DateTimeOffset> _lastEventByRoot = new(StringComparer.OrdinalIgnoreCase);

    private ManagementEventWatcher? _insertWatcher;
    private ManagementEventWatcher? _removeWatcher;

    public int DebounceMs { get; set; } = 2000;

    public event EventHandler<DetectedDrive>? DriveInserted;
    public event EventHandler<string>? DriveRemoved;

    public DriveWatcherService(ILogger logger)
    {
        _logger = logger;
    }

    public void Start()
    {
        Stop();

        // EventType 2 = insert, 3 = remove.
        _insertWatcher = new ManagementEventWatcher(new WqlEventQuery("SELECT * FROM Win32_VolumeChangeEvent WHERE EventType = 2"));
        _insertWatcher.EventArrived += (_, e) => OnVolumeEventArrived(isInsert: true, e);
        _insertWatcher.Start();

        _removeWatcher = new ManagementEventWatcher(new WqlEventQuery("SELECT * FROM Win32_VolumeChangeEvent WHERE EventType = 3"));
        _removeWatcher.EventArrived += (_, e) => OnVolumeEventArrived(isInsert: false, e);
        _removeWatcher.Start();

        _logger.Info("DriveWatcher started.");
    }

    public void Stop()
    {
        if (_insertWatcher is not null)
        {
            _insertWatcher.Stop();
            _insertWatcher.Dispose();
            _insertWatcher = null;
        }

        if (_removeWatcher is not null)
        {
            _removeWatcher.Stop();
            _removeWatcher.Dispose();
            _removeWatcher = null;
        }
    }

    private void OnVolumeEventArrived(bool isInsert, EventArrivedEventArgs e)
    {
        try
        {
            var driveNameObj = e.NewEvent.Properties["DriveName"]?.Value;
            var driveName = driveNameObj as string;
            if (string.IsNullOrWhiteSpace(driveName))
                return;

            var root = PathHelpers.NormalizeDriveRoot(driveName);

            if (IsDebounced(root))
                return;

            if (isInsert)
            {
                var detected = TryDetectDrive(root);
                if (detected is null)
                    return;

                _logger.Info($"Drive inserted: {detected.DriveLetter} Root={detected.RootPath} Label={detected.VolumeLabel} Removable={detected.IsRemovable} DCIM={detected.HasDcimFolder}");
                DriveInserted?.Invoke(this, detected);
            }
            else
            {
                _logger.Info($"Drive removed: {root}");
                DriveRemoved?.Invoke(this, root);
            }
        }
        catch (Exception ex)
        {
            _logger.Error("DriveWatcher event handling failed.", ex);
        }
    }

    private bool IsDebounced(string root)
    {
        var now = DateTimeOffset.Now;
        var last = _lastEventByRoot.GetOrAdd(root, _ => DateTimeOffset.MinValue);
        if ((now - last).TotalMilliseconds < DebounceMs)
            return true;

        _lastEventByRoot[root] = now;
        return false;
    }

    private DetectedDrive? TryDetectDrive(string rootPath)
    {
        try
        {
            var di = new DriveInfo(rootPath);
            if (!di.IsReady)
                return null;

            var hasDcim = Directory.Exists(Path.Combine(rootPath, "DCIM"));
            var isRemovable = di.DriveType == DriveType.Removable;

            // Allow testing with non-removable drives if they look like a camera card (DCIM).
            if (!isRemovable && !hasDcim)
                return null;

            return new DetectedDrive
            {
                RootPath = rootPath,
                DriveLetter = di.Name.TrimEnd('\\'),
                VolumeLabel = SafeGetVolumeLabel(di),
                IsRemovable = isRemovable,
                HasDcimFolder = hasDcim
            };
        }
        catch
        {
            return null;
        }
    }

    private static string? SafeGetVolumeLabel(DriveInfo di)
    {
        try { return di.VolumeLabel; }
        catch { return null; }
    }

    public void Dispose()
    {
        Stop();
        GC.SuppressFinalize(this);
    }
}
