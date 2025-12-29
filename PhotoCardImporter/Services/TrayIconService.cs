using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace PhotoCardImporter.Services;

public sealed class TrayIconService : IDisposable
{
    private readonly ILogger _logger;
    private readonly NotifyIcon _notifyIcon;

    public TrayIconService(ILogger logger, Action onOpen, Action onSettings, Action onExit)
    {
        _logger = logger;

        var icon = TryLoadAppIcon() ?? SystemIcons.Application;

        var menu = new ContextMenuStrip();
        menu.Items.Add("Open", null, (_, _) => onOpen());
        menu.Items.Add("Settings", null, (_, _) => onSettings());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => onExit());

        _notifyIcon = new NotifyIcon
        {
            Icon = icon,
            Text = "Photo Card Importer",
            ContextMenuStrip = menu,
            Visible = true
        };

        _notifyIcon.DoubleClick += (_, _) => onOpen();

        _logger.Info("Tray icon started.");
    }

    private static Icon? TryLoadAppIcon()
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "AppIcon.ico");
            return File.Exists(path) ? new Icon(path) : null;
        }
        catch
        {
            return null;
        }
    }

    public void ShowBalloon(string title, string message)
    {
        try
        {
            _notifyIcon.BalloonTipTitle = title;
            _notifyIcon.BalloonTipText = message;
            _notifyIcon.ShowBalloonTip(3000);
        }
        catch
        {
        }
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        GC.SuppressFinalize(this);
    }
}
