using System.Security;
using System.IO;
using System.Text.Json;
using System.ComponentModel;
using System.Windows;
using System.Runtime.InteropServices;
using System.Security.Principal;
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
    private SingleInstanceGuard? _singleInstanceGuard;
    private HwndSource? _hotKeySource;
    private string? _registeredHotKeyShortcut;
    private string? _lastAttemptedHotKeyShortcut;
    private int? _registeredHotKeyId;
    private readonly HashSet<int> _registeredHotKeyIds = [];
    private int _nextHotKeyId = 9000;
    private bool _hotKeyHookAttached;
    private OrbitNotification? _lastOrbitNotification;
    private bool _isExiting;
    private bool _isCleaned;
    private bool? _appliedStartupPreference;
    private OrbitTheme? _appliedTheme;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            var userSid = WindowsIdentity.GetCurrent().User?.Value
                ?? throw new InvalidOperationException("Could not determine the current Windows user.");
            _singleInstanceGuard = new SingleInstanceGuard($@"Local\OrbitDesktop-{userSid}");
            if (!_singleInstanceGuard.IsPrimaryInstance)
            {
                _singleInstanceGuard.Dispose();
                _singleInstanceGuard = null;
                Shutdown();
                return;
            }
        }
        catch (Exception exception) when (
            exception is UnauthorizedAccessException or System.Security.SecurityException or
                InvalidOperationException or IOException)
        {
            System.Windows.MessageBox.Show(
                $"Orbit could not establish single-instance protection.{Environment.NewLine}{exception.Message}",
                "Orbit Desktop",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
            Shutdown(-1);
            return;
        }

        var settingsStore = new JsonSettingsStore();
        SettingsService settings;
        try
        {
            settings = new SettingsService(settingsStore);
        }
        catch (Exception exception) when (
            exception is JsonException or InvalidDataException or ArgumentException)
        {
            var decision = System.Windows.MessageBox.Show(
                $"Orbit settings are invalid or corrupted.{Environment.NewLine}{exception.Message}{Environment.NewLine}{Environment.NewLine}" +
                "Would you like Orbit to back up this file and start with default settings?",
                "Orbit Desktop — Settings Recovery",
                System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Warning);
            if (decision != System.Windows.MessageBoxResult.Yes)
            {
                Shutdown(-1);
                return;
            }

            try
            {
                var backupPath = settingsStore.BackupExistingSettings();
                settingsStore.Save(new OrbitSettings());
                settings = new SettingsService(settingsStore);
                System.Windows.MessageBox.Show(
                    $"Orbit started with default settings. The previous file was preserved at:{Environment.NewLine}{backupPath}",
                    "Orbit Desktop",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Information);
            }
            catch (Exception recoveryException) when (
                recoveryException is IOException or UnauthorizedAccessException or JsonException or AggregateException or
                    ArgumentException or InvalidOperationException)
            {
                System.Windows.MessageBox.Show(
                    $"Settings recovery failed. The original settings were not intentionally discarded.{Environment.NewLine}{recoveryException.Message}",
                    "Orbit Desktop",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Error);
                Shutdown(-1);
                return;
            }
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or SecurityException or InvalidOperationException)
        {
            System.Windows.MessageBox.Show(
                $"Orbit settings could not be accessed.{Environment.NewLine}{exception.Message}",
                "Orbit Desktop",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
            Shutdown(-1);
            return;
        }

        _settings = settings;
        try
        {
            InitializeOrbit(settings);
        }
        catch (Exception exception) when (
            exception is ExternalException or AggregateException or InvalidOperationException or
                IOException or UnauthorizedAccessException or SecurityException or ArgumentException or
                System.Windows.Markup.XamlParseException)
        {
            Cleanup();
            ShowIntegrationError("Orbit could not finish initializing.", exception);
            Shutdown(-1);
        }
    }

    private void InitializeOrbit(SettingsService settings)
    {
        ApplyTheme(settings.Current.Theme);
        var island = new IslandService();
        _island = island;
        _notificationService = new NotificationService();
        _startupManager = new WindowsStartupManager();
        var mainWindow = new MainWindow(island, settings);
        _mainWindow = mainWindow;
        _dockWindow = new DockWindow(settings);
        _widgetWindow = new WidgetWindow(settings, island);
        var powerMonitor = new WindowsPowerMonitor(island);
        _powerMonitor = powerMonitor;
        var windowBehavior = new OrbitWindowBehavior(mainWindow, settings);
        _windowBehavior = windowBehavior;
        var trayIcon = new OrbitTrayIcon(island, settings);
        _trayIcon = trayIcon;
        island.StatusChanged += Island_StatusChanged;

        settings.SettingsChanged += Settings_SettingsChanged;
        powerMonitor.ErrorOccurred += PowerMonitor_ErrorOccurred;
        trayIcon.ToggleIslandRequested += TrayIcon_ToggleIslandRequested;
        trayIcon.ControlCenterRequested += ShowControlCenter;
        trayIcon.NotificationsRequested += ShowNotifications;
        trayIcon.DockRequested += ToggleDock;
        trayIcon.WidgetsRequested += ToggleWidgets;
        trayIcon.ExitRequested += ExitOrbit;

        try
        {
            powerMonitor.Attach(mainWindow);
        }
        catch (Win32Exception exception)
        {
            PowerMonitor_ErrorOccurred(exception);
        }
        windowBehavior.Attach();
        ApplyStartupPreference(settings.Current.StartWithWindows);
        RegisterControlCenterHotKey(settings.Current.CenterActivationShortcut);
        MainWindow = mainWindow;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Cleanup();
        base.OnExit(e);
    }

    private void Settings_SettingsChanged(Orbit.Core.Models.OrbitSettings settings)
    {
        if (_appliedTheme != settings.Theme)
        {
            ApplyTheme(settings.Theme);
        }

        ApplyStartupPreference(settings.StartWithWindows);
        if (!settings.EnableControlCenter)
        {
            _controlCenterWindow?.Close();
        }

        if (!settings.EnableNotifications)
        {
            _notificationWindow?.Close();
        }

        if (_registeredHotKeyShortcut == settings.CenterActivationShortcut)
        {
            _lastAttemptedHotKeyShortcut = null;
        }
        else if (
            _lastAttemptedHotKeyShortcut != settings.CenterActivationShortcut)
        {
            RegisterControlCenterHotKey(settings.CenterActivationShortcut);
        }
    }

    private void ApplyTheme(OrbitTheme theme)
    {
        var themeName = theme == OrbitTheme.Light ? "Light" : "Dark";
        var source = new Uri(
            $"pack://application:,,,/Orbit.App;component/Themes/OrbitTheme.{themeName}.xaml",
            UriKind.Absolute);
        var dictionaries = Resources.MergedDictionaries;
        dictionaries.Clear();
        dictionaries.Add(new ResourceDictionary { Source = source });
        _appliedTheme = theme;
    }

    private void TrayIcon_ToggleIslandRequested()
    {
        TryUpdateSettings(settings => settings.EnableIsland = !settings.EnableIsland);
    }

    private void Island_StatusChanged(OrbitStatus status)
    {
        if (_notificationService is null || _settings is null ||
            status.Notification is not { } notification ||
            notification == _lastOrbitNotification)
        {
            return;
        }

        _lastOrbitNotification = notification;
        _notificationService.AddIfEnabled(
            _settings.Current.EnableNotifications,
            notification.Title,
            notification.Message,
            NotificationCategory.General);
    }

    private void ApplyStartupPreference(bool enabled)
    {
        if (_startupManager is null)
        {
            return;
        }

        if (_appliedStartupPreference is null)
        {
            try
            {
                _appliedStartupPreference = _startupManager.IsEnabled();
            }
            catch (Exception exception) when (
                exception is UnauthorizedAccessException or SecurityException or IOException or InvalidOperationException)
            {
                ShowIntegrationError("Windows startup setting could not be read.", exception);
                return;
            }
        }

        try
        {
            if (_appliedStartupPreference == enabled &&
                (!enabled || _startupManager.IsCurrentCommand()))
            {
                return;
            }
        }
        catch (Exception exception) when (
            exception is UnauthorizedAccessException or SecurityException or IOException or InvalidOperationException)
        {
            ShowIntegrationError("Windows startup command could not be verified.", exception);
            return;
        }

        try
        {
            _startupManager.Apply(enabled);
            _appliedStartupPreference = enabled;
        }
        catch (Exception exception) when (
            exception is UnauthorizedAccessException or SecurityException or IOException or InvalidOperationException)
        {
            ShowIntegrationError("Windows startup setting could not be updated.", exception);
            if (_settings is not null &&
                _settings.Current.StartWithWindows != _appliedStartupPreference.Value)
            {
                try
                {
                    var appliedPreference = _appliedStartupPreference.Value;
                    _settings.Update(settings => settings.StartWithWindows = appliedPreference);
                }
                catch (Exception rollbackException) when (
                    rollbackException is UnauthorizedAccessException or SecurityException or IOException or
                        System.Text.Json.JsonException or AggregateException or ArgumentException or InvalidOperationException)
                {
                    ShowIntegrationError("The saved startup preference could not be rolled back.", rollbackException);
                }
            }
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
            if (!TryUpdateSettings(settings => settings.EnableControlCenter = true))
            {
                return;
            }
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

        ControlCenterWindow? window = null;
        try
        {
            window = new ControlCenterWindow(_settings, _island, ExitOrbit);
            window.Closed += (_, _) =>
            {
                if (ReferenceEquals(_controlCenterWindow, window))
                {
                    _controlCenterWindow = null;
                }
            };
            PositionPanel(window, SystemParameters.WorkArea);
            _controlCenterWindow = window;
            window.Show();
            window.Activate();
        }
        catch (Exception exception) when (
            exception is ExternalException or AggregateException or InvalidOperationException or
                IOException or UnauthorizedAccessException or SecurityException or ArgumentException or
                System.Windows.Markup.XamlParseException)
        {
            if (ReferenceEquals(_controlCenterWindow, window))
            {
                _controlCenterWindow = null;
            }

            var errors = new List<Exception> { exception };
            if (window is not null)
            {
                TryCleanup(window.Close, errors);
            }

            ShowIntegrationError("The Control Center could not be opened.", errors.Count == 1
                ? exception
                : new AggregateException(errors));
        }
    }

    private void ShowNotifications()
    {
        var notificationService = _notificationService;
        if (_settings is null || notificationService is null || _isExiting)
        {
            return;
        }

        if (!_settings.Current.EnableNotifications)
        {
            if (!TryUpdateSettings(settings => settings.EnableNotifications = true))
            {
                return;
            }
        }

        if (_notificationWindow is { IsVisible: true })
        {
            _notificationWindow.Activate();
            return;
        }

        NotificationWindow? window = null;
        try
        {
            window = new NotificationWindow(notificationService);
            PositionPanel(window, SystemParameters.WorkArea);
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
        catch (Exception exception) when (
            exception is ExternalException or AggregateException or InvalidOperationException or IOException or
                UnauthorizedAccessException or SecurityException or ArgumentException or
                System.Windows.Markup.XamlParseException)
        {
            if (ReferenceEquals(_notificationWindow, window))
            {
                _notificationWindow = null;
            }

            var errors = new List<Exception> { exception };
            if (window is not null)
            {
                TryCleanup(window.Close, errors);
            }

            ShowIntegrationError("The notification panel could not be opened.", errors.Count == 1
                ? exception
                : new AggregateException(errors));
        }
    }

    private static void PositionPanel(Window window, Rect workArea)
    {
        var availableWidth = Math.Max(1, workArea.Width - 24);
        var availableHeight = Math.Max(1, workArea.Height - 24);
        window.MinWidth = Math.Min(window.MinWidth, availableWidth);
        window.MinHeight = Math.Min(window.MinHeight, availableHeight);
        window.MaxWidth = availableWidth;
        window.MaxHeight = availableHeight;
        window.Width = Math.Min(window.Width, availableWidth);
        window.Height = Math.Min(window.Height, availableHeight);
        window.Left = Math.Clamp(
            workArea.Right - window.Width - 18,
            workArea.Left,
            Math.Max(workArea.Left, workArea.Right - window.Width));
        window.Top = Math.Clamp(
            workArea.Top + 58,
            workArea.Top,
            Math.Max(workArea.Top, workArea.Bottom - window.Height));
    }

    private void ToggleDock()
    {
        TryUpdateSettings(settings => settings.EnableDock = !settings.EnableDock);
    }

    private void ToggleWidgets()
    {
        TryUpdateSettings(settings => settings.EnableWidgets = !settings.EnableWidgets);
    }

    private bool TryUpdateSettings(Action<OrbitSettings> update)
    {
        if (_settings is null)
        {
            return false;
        }

        try
        {
            _settings.Update(update);
            return true;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or SecurityException or
                System.Text.Json.JsonException or AggregateException or ArgumentException or InvalidOperationException)
        {
            ShowIntegrationError("Orbit settings could not be saved.", exception);
            return false;
        }
    }

    private void RegisterControlCenterHotKey(string shortcut)
    {
        if (_mainWindow is null || _registeredHotKeyShortcut == shortcut)
        {
            return;
        }

        _lastAttemptedHotKeyShortcut = shortcut;
        if (!HotKeyShortcutParser.TryParse(shortcut, out var combination))
        {
            ShowIntegrationError(
                "The Control Center shortcut could not be registered.",
                new ArgumentException("Use unique modifiers and one letter or digit, for example Alt+C."));
            return;
        }

        var handle = new WindowInteropHelper(_mainWindow).EnsureHandle();
        var source = HwndSource.FromHwnd(handle);
        if (source is null)
        {
            ShowIntegrationError(
                "The Control Center shortcut could not be registered.",
                new InvalidOperationException("Could not obtain the Orbit window message source."));
            return;
        }

        var hotKeyId = ++_nextHotKeyId;
        const uint noRepeat = 0x4000;
        if (!_hotKeyHookAttached)
        {
            try
            {
                source.AddHook(HotKeyHook);
                _hotKeySource = source;
                _hotKeyHookAttached = true;
            }
            catch (Exception exception) when (
                exception is ExternalException or InvalidOperationException)
            {
                ShowIntegrationError("The Control Center shortcut could not be registered.", exception);
                return;
            }
        }

        Marshal.SetLastPInvokeError(0);
        if (!RegisterHotKey(source.Handle, hotKeyId, combination.Modifiers | noRepeat, combination.VirtualKey))
        {
            ShowIntegrationError(
                "The Control Center shortcut could not be registered.",
                new Win32Exception(Marshal.GetLastPInvokeError()));
            return;
        }

        if (_registeredHotKeyId is int oldHotKeyId)
        {
            Marshal.SetLastPInvokeError(0);
            if (!UnregisterHotKey(source.Handle, oldHotKeyId))
            {
                var unregisterError = new Win32Exception(Marshal.GetLastPInvokeError());
                Marshal.SetLastPInvokeError(0);
                if (!UnregisterHotKey(source.Handle, hotKeyId))
                {
                    var cleanupError = new Win32Exception(Marshal.GetLastPInvokeError());
                    _registeredHotKeyIds.Add(hotKeyId);
                    ShowIntegrationError(
                        "The previous Control Center shortcut could not be replaced or fully cleaned up.",
                        new AggregateException(unregisterError, cleanupError));
                    return;
                }

                ShowIntegrationError("The previous Control Center shortcut could not be replaced.", unregisterError);
                return;
            }

            _registeredHotKeyIds.Remove(oldHotKeyId);
        }

        _registeredHotKeyIds.Add(hotKeyId);
        _registeredHotKeyId = hotKeyId;
        _registeredHotKeyShortcut = shortcut;
        _lastAttemptedHotKeyShortcut = null;
    }

    private IntPtr HotKeyHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == 0x0312 && _registeredHotKeyIds.Contains(wParam.ToInt32()))
        {
            ShowControlCenter();
            handled = true;
        }
        return IntPtr.Zero;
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
        try
        {
            Cleanup();
        }
        finally
        {
            Shutdown();
        }
    }

    private void Cleanup()
    {
        if (_isCleaned)
        {
            return;
        }

        _isCleaned = true;
        var cleanupErrors = new List<Exception>();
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
            TryCleanup(_powerMonitor.Dispose, cleanupErrors);
        }

        if (_windowBehavior is not null)
        {
            TryCleanup(_windowBehavior.Dispose, cleanupErrors);
        }

        if (_trayIcon is not null)
        {
            _trayIcon.ToggleIslandRequested -= TrayIcon_ToggleIslandRequested;
            _trayIcon.ControlCenterRequested -= ShowControlCenter;
            _trayIcon.NotificationsRequested -= ShowNotifications;
            _trayIcon.DockRequested -= ToggleDock;
            _trayIcon.WidgetsRequested -= ToggleWidgets;
            _trayIcon.ExitRequested -= ExitOrbit;
            TryCleanup(_trayIcon.Dispose, cleanupErrors);
        }

        if (_hotKeySource is not null && _hotKeyHookAttached)
        {
            foreach (var registeredHotKeyId in _registeredHotKeyIds)
            {
                Marshal.SetLastPInvokeError(0);
                if (!UnregisterHotKey(_hotKeySource.Handle, registeredHotKeyId))
                {
                    cleanupErrors.Add(new Win32Exception(Marshal.GetLastPInvokeError()));
                }
            }

            var source = _hotKeySource;
            TryCleanup(() => source.RemoveHook(HotKeyHook), cleanupErrors);
            _hotKeyHookAttached = false;
            _hotKeySource = null;
            _registeredHotKeyId = null;
            _registeredHotKeyShortcut = null;
            _registeredHotKeyIds.Clear();
        }

        TryCleanup(() => _controlCenterWindow?.Close(), cleanupErrors);
        TryCleanup(() => _notificationWindow?.Close(), cleanupErrors);
        TryCleanup(() => _dockWindow?.Close(), cleanupErrors);
        TryCleanup(() => _widgetWindow?.Close(), cleanupErrors);
        TryCleanup(() => _mainWindow?.CloseForShutdown(), cleanupErrors);

        if (_singleInstanceGuard is not null)
        {
            var guard = _singleInstanceGuard;
            _singleInstanceGuard = null;
            TryCleanup(guard.Dispose, cleanupErrors);
        }

        if (cleanupErrors.Count == 1)
        {
            ShowIntegrationError("Orbit encountered an error while releasing system resources.", cleanupErrors[0]);
        }
        else if (cleanupErrors.Count > 1)
        {
            ShowIntegrationError(
                "Orbit encountered errors while releasing system resources.",
                new AggregateException(cleanupErrors));
        }
    }

    private static void TryCleanup(Action cleanup, ICollection<Exception> errors)
    {
        try
        {
            cleanup();
        }
        catch (Exception exception) when (
            exception is ExternalException or AggregateException or
                InvalidOperationException or IOException or UnauthorizedAccessException or
                SecurityException or ArgumentException or ApplicationException or SynchronizationLockException)
        {
            errors.Add(exception);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
