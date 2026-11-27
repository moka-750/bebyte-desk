using System.Drawing;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;
using Orbit.Core.Models;
using Orbit.Core.Services;

namespace Orbit.App.Integrations;

public sealed class OrbitTrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly Forms.ContextMenuStrip _menu;
    private readonly IslandService _islandService;
    private readonly SettingsService _settingsService;
    private OrbitNotification? _lastNotification;
    private bool _disposed;

    public OrbitTrayIcon(IslandService islandService, SettingsService settingsService)
    {
        _islandService = islandService;
        _settingsService = settingsService;
        _menu = new Forms.ContextMenuStrip();
        _menu.Items.Add("Toggle Orbit Island", null, (_, _) => ToggleIslandRequested?.Invoke());
        _menu.Items.Add("Open Control Center", null, (_, _) => ControlCenterRequested?.Invoke());
        _menu.Items.Add("Open Notifications", null, (_, _) => NotificationsRequested?.Invoke());
        _menu.Items.Add("Toggle Dock", null, (_, _) => DockRequested?.Invoke());
        _menu.Items.Add("Toggle Widgets", null, (_, _) => WidgetsRequested?.Invoke());
        _menu.Items.Add(new Forms.ToolStripSeparator());
        _menu.Items.Add("Exit Orbit", null, (_, _) => ExitRequested?.Invoke());

        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Orbit Desktop",
            ContextMenuStrip = _menu,
            Visible = true
        };
        _notifyIcon.DoubleClick += NotifyIcon_DoubleClick;
        _islandService.StatusChanged += IslandService_StatusChanged;
    }

    public event Action? ToggleIslandRequested;
    public event Action? ControlCenterRequested;
    public event Action? ExitRequested;
    public event Action? NotificationsRequested;
    public event Action? DockRequested;
    public event Action? WidgetsRequested;

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _islandService.StatusChanged -= IslandService_StatusChanged;
        _notifyIcon.DoubleClick -= NotifyIcon_DoubleClick;
        var errors = new List<Exception>();
        TryCleanup(() => _notifyIcon.Visible = false, errors);
        TryCleanup(_notifyIcon.Dispose, errors);
        TryCleanup(_menu.Dispose, errors);
        if (errors.Count > 0)
        {
            throw new AggregateException("The Orbit tray icon could not be fully disposed.", errors);
        }
    }

    private void NotifyIcon_DoubleClick(object? sender, EventArgs e)
    {
        ControlCenterRequested?.Invoke();
    }

    private void IslandService_StatusChanged(OrbitStatus status)
    {
        if (_disposed)
        {
            return;
        }

        if (!System.Windows.Application.Current.Dispatcher.CheckAccess())
        {
            System.Windows.Application.Current.Dispatcher.BeginInvoke(
                () => IslandService_StatusChanged(status));
            return;
        }

        if (!_settingsService.Current.EnableNotifications ||
            status.Notification is not { } notification ||
            notification == _lastNotification)
        {
            return;
        }

        _lastNotification = notification;
        _notifyIcon.ShowBalloonTip(
            5000,
            notification.Title,
            notification.Message,
            Forms.ToolTipIcon.Info);
    }

    private static void TryCleanup(Action cleanup, ICollection<Exception> errors)
    {
        try
        {
            cleanup();
        }
        catch (Exception exception) when (
            exception is ExternalException or InvalidOperationException or ArgumentException)
        {
            errors.Add(exception);
        }
    }
}
