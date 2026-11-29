using System.Drawing;
using System.Windows.Forms;

namespace GamepadOverlay.App.Tray;

internal sealed class TrayIcon : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _showItem;
    private readonly ToolStripMenuItem _dragItem;
    private readonly Icon _icon;
    private bool _disposed;

    public TrayIcon(bool overlayVisible, bool clickThrough)
    {
        _icon = LoadIcon();

        _menu = new ContextMenuStrip();
        _showItem = new ToolStripMenuItem("Show overlay", null, (_, _) => ToggleOverlayRequested?.Invoke())
        {
            CheckOnClick = false,
            Checked = overlayVisible,
        };

        _dragItem = new ToolStripMenuItem("Allow dragging (disables click-through)")
        {
            CheckOnClick = false,
            Checked = !clickThrough,
        };
        _dragItem.Click += (_, _) => AllowDraggingChanged?.Invoke(!_dragItem.Checked);

        var settingsItem = new ToolStripMenuItem("Settings...");
        settingsItem.Click += (_, _) => SettingsRequested?.Invoke();

        var telemetryItem = new ToolStripMenuItem("Telemetry dashboard...");
        telemetryItem.Click += (_, _) => TelemetryRequested?.Invoke();

        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => ExitRequested?.Invoke();

        _menu.Items.Add(_showItem);
        _menu.Items.Add(_dragItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(settingsItem);
        _menu.Items.Add(telemetryItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(exitItem);

        _notifyIcon = new NotifyIcon
        {
            Icon = _icon,
            Text = overlayVisible ? "GamepadOverlay" : "GamepadOverlay (hidden)",
            ContextMenuStrip = _menu,
            Visible = true,
        };
        _notifyIcon.DoubleClick += (_, _) => ToggleOverlayRequested?.Invoke();
    }

    public event Action? ToggleOverlayRequested;
    public event Action? SettingsRequested;
    public event Action? TelemetryRequested;
    public event Action? ExitRequested;

    /// <summary>True means click-through was disabled so the overlay can be dragged.</summary>
    public event Action<bool>? AllowDraggingChanged;

    public void UpdateState(bool overlayVisible, bool clickThrough)
    {
        if (_disposed)
        {
            return;
        }

        _showItem.Checked = overlayVisible;
        _dragItem.Checked = !clickThrough;
        _notifyIcon.Text = overlayVisible ? "GamepadOverlay" : "GamepadOverlay (hidden)";
    }

    private static Icon LoadIcon()
    {
        try
        {
            var uri = new Uri("pack://application:,,,/Assets/app.ico", UriKind.Absolute);
            Stream? stream = System.Windows.Application.GetResourceStream(uri)?.Stream;
            if (stream is not null)
            {
                using (stream)
                {
                    return new Icon(stream);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UriFormatException)
        {
            // Fall back to the generic application icon.
        }

        return (Icon)SystemIcons.Application.Clone();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _menu.Dispose();
        _icon.Dispose();
    }
}
