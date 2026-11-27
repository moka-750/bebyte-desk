using System.Security;
using System.IO;
using System.Text.Json;
using System.ComponentModel;
using System.Windows;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using Orbit.Core.Models;
using Orbit.App.Integrations;
using Orbit.Core.Services;

namespace Orbit.App;

public partial class App : System.Windows.Application
{
    private SettingsService? _settings;
    private IslandService? _island;
    private WindowsStartupManager? _startupManager;
    private WindowsPowerMonitor? _powerMonitor;
    private OrbitWindowBehavior? _windowBehavior;
    private OrbitTrayIcon? _trayIcon;
    private MainWindow? _mainWindow;
    private ControlCenterWindow? _controlCenterWindow;
    private NotificationWindow? _notificationWindow;
    private DockWindow? _dockWindow;
    private WidgetWindow? _widgetWindow;
    private NotificationService? _notificationService;
    private HwndSource? _hotKeySource;
    private string? _appliedHotKey;
    private const int OrbitHotKeyId = 9001;
    private OrbitNotification? _lastOrbitNotification;
    private bool _isExiting;
    private bool _isCleaned;
    private bool? _appliedStartupPreference;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        SettingsService settings;
        try
        {
            settings = new SettingsService(new JsonSettingsStore());
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            System.Windows.MessageBox.Show(
                $"Orbit settings could not be loaded.{Environment.NewLine}{exception.Message}",
                "Orbit Desktop",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
            Shutdown(-1);
            return;
        }

        _settings = settings;
        var island = new IslandService();
        _island = island;
        _notificationService = new NotificationService();
        _startupManager = new WindowsStartupManager();
        _mainWindow = new MainWindow(island, settings);
        _dockWindow = new DockWindow(settings);
        _widgetWindow = new WidgetWindow(settings, island);
        _powerMonitor = new WindowsPowerMonitor(island);
        _windowBehavior = new OrbitWindowBehavior(_mainWindow, settings);
        _trayIcon = new OrbitTrayIcon(island, settings);
        island.StatusChanged += Island_StatusChanged;

        _settings.SettingsChanged += Settings_SettingsChanged;
        _powerMonitor.ErrorOccurred += PowerMonitor_ErrorOccurred;
        _trayIcon.ToggleIslandRequested += TrayIcon_ToggleIslandRequested;
        _trayIcon.ControlCenterRequested += ShowControlCenter;
        _trayIcon.NotificationsRequested += ShowNotifications;
        _trayIcon.DockRequested += ToggleDock;
        _trayIcon.WidgetsRequested += ToggleWidgets;
        _trayIcon.ExitRequested += ExitOrbit;

        try
        {
            _powerMonitor.Attach(_mainWindow);
        }
        catch (Win32Exception exception)
        {
            PowerMonitor_ErrorOccurred(exception);
        }
        _windowBehavior.Attach();
        ApplyStartupPreference(_settings.Current.StartWithWindows);
        RegisterControlCenterHotKey(settings.Current.CenterActivationShortcut);
        MainWindow = _mainWindow;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Cleanup();
        base.OnExit(e);
    }

    private void Settings_SettingsChanged(Orbit.Core.Models.OrbitSettings settings)
    {
        ApplyStartupPreference(settings.StartWithWindows);
        if (!settings.EnableControlCenter)
        {
            _controlCenterWindow?.Close();
        }
        if (_appliedHotKey != settings.CenterActivationShortcut)
        {
            RegisterControlCenterHotKey(settings.CenterActivationShortcut);
        }
    }

    private void TrayIcon_ToggleIslandRequested()
    {
        if (_settings is null)
        {
            return;
        }

        _settings.Update(settings => settings.EnableIsland = !settings.EnableIsland);
    }

    private void Island_StatusChanged(OrbitStatus status)
    {
        if (_notificationService is null ||
            status.Notification is not { } notification ||
            notification == _lastOrbitNotification)
        {
            return;
        }

        _lastOrbitNotification = notification;
        _notificationService.Add(notification.Title, notification.Message, NotificationCategory.General);
    }

    private void ApplyStartupPreference(bool enabled)
    {
        if (_appliedStartupPreference == enabled)
        {
            return;
        }

        try
        {
            _startupManager?.Apply(enabled);
            _appliedStartupPreference = enabled;
        }
        catch (UnauthorizedAccessException exception)
        {
            ShowIntegrationError("Windows startup setting could not be updated.", exception);
        }
        catch (SecurityException exception)
        {
            ShowIntegrationError("Windows startup setting could not be updated.", exception);
        }
        catch (IOException exception)
        {
            ShowIntegrationError("Windows startup setting could not be updated.", exception);
        }
        catch (InvalidOperationException exception)
        {
            ShowIntegrationError("Windows startup setting could not be updated.", exception);
        }
    }

    private void ShowControlCenter()
    {
        if (_settings is null || _isExiting)
        {
            return;
        }

        if (!_settings.Current.EnableControlCenter)
        {
            _settings.Update(settings => settings.EnableControlCenter = true);
        }

        if (_controlCenterWindow is { IsVisible: true })
        {
            _controlCenterWindow.Activate();
            return;
        }

        if (_island is null)
        {
            return;
        }

        var window = new ControlCenterWindow(_settings, _island, ExitOrbit);
        window.Closed += (_, _) =>
        {
            if (ReferenceEquals(_controlCenterWindow, window))
            {
                _controlCenterWindow = null;
            }
        };
        var workArea = SystemParameters.WorkArea;
        window.Left = workArea.Right - window.Width - 18;
        window.Top = workArea.Top + 58;
        _controlCenterWindow = window;
        window.Show();
        window.Activate();
    }

    private void ShowNotifications()
    {
        if (_settings is null || _notificationService is null || _isExiting)
        {
            return;
        }

        if (!_settings.Current.EnableNotifications)
        {
            _settings.Update(settings => settings.EnableNotifications = true);
        }

        if (_notificationWindow is { IsVisible: true })
        {
            _notificationWindow.Activate();
            return;
        }

        var workArea = SystemParameters.WorkArea;
        var window = new NotificationWindow(_notificationService);
        window.Left = workArea.Right - window.Width - 18;
        window.Top = workArea.Top + 58;
        window.Closed += (_, _) =>
        {
            if (ReferenceEquals(_notificationWindow, window))
            {
                _notificationWindow = null;
            }
        };
        _notificationWindow = window;
        window.Show();
        window.Activate();
    }

    private void ToggleDock()
    {
        _settings?.Update(settings => settings.EnableDock = !settings.EnableDock);
    }

    private void ToggleWidgets()
    {
        _settings?.Update(settings => settings.EnableWidgets = !settings.EnableWidgets);
    }

    private void RegisterControlCenterHotKey(string shortcut)
    {
        if (_mainWindow is null)
        {
            return;
        }

        if (_hotKeySource is not null)
        {
            UnregisterHotKey(_hotKeySource.Handle, OrbitHotKeyId);
            _hotKeySource.RemoveHook(HotKeyHook);
            _hotKeySource.Dispose();
            _hotKeySource = null;
        }

        var parsed = ParseShortcut(shortcut);
        if (parsed is null)
        {
            _appliedHotKey = shortcut;
            ShowIntegrationError(
                "The Control Center shortcut could not be registered.",
                new InvalidOperationException("Use a modifier and key, for example Alt+C."));
            return;
        }

        var handle = new WindowInteropHelper(_mainWindow).EnsureHandle();
        _hotKeySource = HwndSource.FromHwnd(handle) ?? HwndSource.FromVisual(_mainWindow) as HwndSource;
        if (_hotKeySource is null)
        {
            return;
        }

        _hotKeySource.AddHook(HotKeyHook);
        if (!RegisterHotKey(_hotKeySource.Handle, OrbitHotKeyId, parsed.Value.Modifiers, parsed.Value.Key))
        {
            ShowIntegrationError(
                "The Control Center shortcut could not be registered.",
                new InvalidOperationException("The shortcut may be in use by another application."));
        }
        _appliedHotKey = shortcut;
    }

    private IntPtr HotKeyHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == 0x0312 && wParam.ToInt32() == OrbitHotKeyId)
        {
            ShowControlCenter();
            handled = true;
        }
        return IntPtr.Zero;
    }

    private static (uint Modifiers, uint Key)? ParseShortcut(string shortcut)
    {
        var parts = shortcut.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2)
        {
            return null;
        }

        uint modifiers = 0;
        foreach (var part in parts[..^1])
        {
            modifiers |= part.ToUpperInvariant() switch
            {
                "ALT" => (uint)0x0001,
                "CTRL" or "CONTROL" => (uint)0x0002,
                "SHIFT" => (uint)0x0004,
                "WIN" or "WINDOWS" => (uint)0x0008,
                _ => 0
            };
        }

        var keyName = parts[^1].ToUpperInvariant();
        if (keyName.Length != 1 || keyName[0] is < 'A' or > 'Z')
        {
            return null;
        }

        return (modifiers, (uint)keyName[0]);
    }

    private void PowerMonitor_ErrorOccurred(Exception exception)
    {
        ShowIntegrationError("Windows battery status could not be read.", exception);
    }

    private void ShowIntegrationError(string message, Exception exception)
    {
        System.Windows.MessageBox.Show(
            $"{message}{Environment.NewLine}{exception.Message}",
            "Orbit Desktop",
            System.Windows.MessageBoxButton.OK,
            System.Windows.MessageBoxImage.Warning);
    }

    private void ExitOrbit()
    {
        if (_isExiting)
        {
            return;
        }

        _isExiting = true;
        Cleanup();
        _mainWindow?.CloseForShutdown();
        Shutdown();
    }

    private void Cleanup()
    {
        if (_isCleaned)
        {
            return;
        }

        _isCleaned = true;
        if (_settings is not null)
        {
            _settings.SettingsChanged -= Settings_SettingsChanged;
        }

        if (_island is not null)
        {
            _island.StatusChanged -= Island_StatusChanged;
        }

        if (_powerMonitor is not null)
        {
            _powerMonitor.ErrorOccurred -= PowerMonitor_ErrorOccurred;
            _powerMonitor.Dispose();
        }

        if (_windowBehavior is not null)
        {
            _windowBehavior.Dispose();
        }

        if (_trayIcon is not null)
        {
            _trayIcon.ToggleIslandRequested -= TrayIcon_ToggleIslandRequested;
            _trayIcon.ControlCenterRequested -= ShowControlCenter;
            _trayIcon.NotificationsRequested -= ShowNotifications;
            _trayIcon.DockRequested -= ToggleDock;
            _trayIcon.WidgetsRequested -= ToggleWidgets;
            _trayIcon.ExitRequested -= ExitOrbit;
            _trayIcon.Dispose();
        }

        if (_hotKeySource is not null)
        {
            UnregisterHotKey(_hotKeySource.Handle, OrbitHotKeyId);
            _hotKeySource.RemoveHook(HotKeyHook);
            _hotKeySource.Dispose();
            _hotKeySource = null;
        }

        _controlCenterWindow?.Close();
        _notificationWindow?.Close();
        _dockWindow?.Close();
        _widgetWindow?.Close();
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
