using System.Drawing;
using System.Windows;
using System.Windows.Forms;
using DesktopCompanion.Config;

namespace DesktopCompanion.Tray;

/// <summary>
/// Manages system tray icon and menu.
/// Provides safe exit and settings access.
/// </summary>
public static class TrayIcon
{
    private static NotifyIcon? _icon;
    private static MainWindow? _mainWindow;

    public static void Initialize(MainWindow window)
    {
        _mainWindow = window;

        _icon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Visible = true,
            Text = "Desktop Companion"
        };

        BuildContextMenu();
        _icon.MouseClick += OnIconClick;
    }

    private static void BuildContextMenu()
    {
        if (_icon == null) return;

        _icon.ContextMenuStrip = new ContextMenuStrip();

        var settingsItem = new ToolStripMenuItem("Settings");
        settingsItem.Click += (_, _) => OnSettingsClicked();
        _icon.ContextMenuStrip.Items.Add(settingsItem);

        _icon.ContextMenuStrip.Items.Add(new ToolStripSeparator());

        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => OnExitClicked();
        _icon.ContextMenuStrip.Items.Add(exitItem);
    }

    private static void OnIconClick(object? sender, MouseEventArgs e)
    {
        // Right-click handled by ContextMenuStrip
        // Left-click brings window to foreground
        if (e.Button == MouseButtons.Left && _mainWindow != null)
        {
            _mainWindow.Show();
            _mainWindow.Activate();
        }
    }

    private static void OnSettingsClicked()
    {
        if (_mainWindow == null) return;

        // Call the MainWindow's OpenSettings method which properly handles the callback
        _mainWindow.OpenSettingsPublic();
    }

    private static void OnExitClicked()
    {
        SaveSettings();
        _icon!.Visible = false;
        System.Windows.Application.Current.Shutdown();
    }

    private static void SaveSettings()
    {
        if (_mainWindow == null) return;

        var settings = Settings.Load();
        settings.WindowX = _mainWindow.Left;
        settings.WindowY = _mainWindow.Top;
        settings.WindowWidth = _mainWindow.Width;
        settings.WindowHeight = _mainWindow.Height;
        settings.Save();
    }

    public static void Cleanup()
    {
        _icon?.Dispose();
    }
}
