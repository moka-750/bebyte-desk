using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows.Threading;
using Orbit.App.Integrations;
using Orbit.Core.Models;
using Orbit.Core.Services;

namespace Orbit.App.Views;

public sealed class ControlCenterViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly SettingsService _settingsService;
    private readonly IslandService _islandService;
    private readonly WindowsAudioService? _audioService;
    private readonly WindowsBrightnessService? _brightnessService;
    private readonly Dispatcher _dispatcher;
    private OrbitSettings _settings;
    private OrbitStatus _status;
    private double _volume;
    private double _brightness;
    private string _audioStatus;
    private string _brightnessStatus;
    private bool _isAudioAvailable;
    private bool _isBrightnessAvailable;
    private string? _settingsError;
    private string? _launchError;
    private bool _disposed;
    private readonly IReadOnlyList<DockMonitorOption> _dockMonitors;

    public ControlCenterViewModel(
        SettingsService settingsService,
        IslandService islandService,
        WindowsAudioService? audioService,
        WindowsBrightnessService? brightnessService,
        string? audioError,
        string? brightnessError)
    {
        _settingsService = settingsService;
        _islandService = islandService;
        _audioService = audioService;
        _brightnessService = brightnessService;
        _dispatcher = Dispatcher.CurrentDispatcher;
        _settings = settingsService.Current;
        _status = islandService.Status;
        _dockMonitors = System.Windows.Forms.Screen.AllScreens
            .Select(screen => new DockMonitorOption(screen.DeviceName, screen.DeviceName))
            .ToArray();
        _audioStatus = audioError is not null
            ? $"Volume unavailable: {audioError}"
            : audioService is null
                ? "Volume control unavailable"
                : "Default output volume";
        _brightnessStatus = brightnessError is not null
            ? $"Brightness unavailable: {brightnessError}"
            : brightnessService?.IsAvailable == true
                ? "Monitor brightness (DDC/CI)"
                : "Unavailable on this display; requires DDC/CI support";

        if (_audioService is not null)
        {
            _audioService.VolumeChanged += AudioService_VolumeChanged;
            try
            {
                _volume = _audioService.Volume * 100;
                _isAudioAvailable = true;
            }
            catch (System.Runtime.InteropServices.COMException exception)
            {
                _audioStatus = $"Volume unavailable: {exception.Message}";
            }
        }

        if (_brightnessService?.IsAvailable == true)
        {
            try
            {
                _brightness = _brightnessService.BrightnessPercentage;
                _isBrightnessAvailable = true;
            }
            catch (System.ComponentModel.Win32Exception exception)
            {
                _brightnessStatus = $"Brightness unavailable: {exception.Message}";
            }
        }

        _settingsService.SettingsChanged += SettingsService_SettingsChanged;
        _islandService.StatusChanged += IslandService_StatusChanged;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool StartWithWindows
    {
        get => _settings.StartWithWindows;
        set => UpdateSettings(settings => settings.StartWithWindows = value);
    }

    public bool EnableIsland
    {
        get => _settings.EnableIsland;
        set => UpdateSettings(settings => settings.EnableIsland = value);
    }

    public bool EnableControlCenter
    {
        get => _settings.EnableControlCenter;
        set => UpdateSettings(settings => settings.EnableControlCenter = value);
    }

    public bool EnableNotifications
    {
        get => _settings.EnableNotifications;
        set => UpdateSettings(settings => settings.EnableNotifications = value);
    }

    public bool EnableDock
    {
        get => _settings.EnableDock;
        set => UpdateSettings(settings => settings.EnableDock = value);
    }

    public bool EnableWidgets
    {
        get => _settings.EnableWidgets;
        set => UpdateSettings(settings => settings.EnableWidgets = value);
    }

    public bool DockAutoHide
    {
        get => _settings.DockAutoHide;
        set => UpdateSettings(settings => settings.DockAutoHide = value);
    }

    public DockPosition DockPosition
    {
        get => _settings.DockPosition;
        set => UpdateSettings(settings => settings.DockPosition = value);
    }

    public string DockMonitorDeviceName
    {
        get => _settings.DockMonitorDeviceName
            ?? System.Windows.Forms.Screen.PrimaryScreen?.DeviceName
            ?? _dockMonitors.FirstOrDefault()?.DeviceName
            ?? string.Empty;
        set
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                UpdateSettings(settings => settings.DockMonitorDeviceName = value);
            }
        }
    }

    public string WidgetMonitorDeviceName
    {
        get => _settings.WidgetMonitorDeviceName
            ?? System.Windows.Forms.Screen.PrimaryScreen?.DeviceName
            ?? _dockMonitors.FirstOrDefault()?.DeviceName
            ?? string.Empty;
        set
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                UpdateSettings(settings => settings.WidgetMonitorDeviceName = value);
            }
        }
    }

    public IReadOnlyList<DockMonitorOption> DockMonitors => _dockMonitors;

    public IReadOnlyList<PinnedApplication> PinnedApplications => _settings.PinnedApplications;

    public string CenterActivationShortcut
    {
        get => _settings.CenterActivationShortcut;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            UpdateSettings(settings => settings.CenterActivationShortcut = value.Trim());
        }
    }

    public bool EnableAnimations
    {
        get => _settings.EnableAnimations;
        set => UpdateSettings(settings => settings.EnableAnimations = value);
    }

    public OrbitTheme Theme
    {
        get => _settings.Theme;
        set => UpdateSettings(settings => settings.Theme = value);
    }

    public IslandPosition IslandPosition
    {
        get => _settings.IslandPosition;
        set => UpdateSettings(settings => settings.IslandPosition = value);
    }

    public double IslandScale
    {
        get => _settings.IslandScale;
        set => UpdateSettings(settings => settings.IslandScale = value);
    }

    public double Volume
    {
        get => _volume;
        set
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Volume must be finite.");
            }

            var boundedValue = Math.Clamp(value, 0, 100);
            if (Math.Abs(_volume - boundedValue) < 0.1)
            {
                return;
            }

            _volume = boundedValue;
            OnPropertyChanged();
            if (_audioService is not null)
            {
                try
                {
                    _audioService.SetVolume((float)(boundedValue / 100));
                    AudioStatus = "Default output volume";
                }
                catch (System.Runtime.InteropServices.COMException exception)
                {
                    AudioStatus = $"Volume control failed: {exception.Message}";
                }
            }
        }
    }

    public double Brightness
    {
        get => _brightness;
        set
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Brightness must be finite.");
            }

            var boundedValue = Math.Clamp(value, 0, 100);
            if (Math.Abs(_brightness - boundedValue) < 0.1)
            {
                return;
            }

            _brightness = boundedValue;
            OnPropertyChanged();
            if (_isBrightnessAvailable && _brightnessService is not null)
            {
                try
                {
                    _brightnessService.SetBrightnessPercentage((int)Math.Round(boundedValue));
                    BrightnessStatus = "Monitor brightness (DDC/CI)";
                }
                catch (System.ComponentModel.Win32Exception exception)
                {
                    BrightnessStatus = $"Brightness control failed: {exception.Message}";
                }
            }
        }
    }

    public string BatteryStatus => _status.BatteryPercentage is int percentage
        ? $"{percentage}% · {(_status.IsCharging ? "Charging" : _status.IsOnAcPower switch
        {
            true => "Connected to power",
            false => "On battery",
            _ => "Power state unknown"
        })}"
        : "Battery information unavailable";

    public string AudioStatus
    {
        get => _audioStatus;
        private set
        {
            _audioStatus = value;
            OnPropertyChanged();
        }
    }

    public string BrightnessStatus
    {
        get => _brightnessStatus;
        private set
        {
            _brightnessStatus = value;
            OnPropertyChanged();
        }
    }

    public string SettingsStatus => _settingsError ?? "Settings are stored locally on this PC";
    public string LaunchStatus => _launchError ?? string.Empty;
    public bool IsAudioAvailable => _isAudioAvailable;
    public bool IsBrightnessAvailable => _isBrightnessAvailable;

    public void ReportSettingsLaunchError(string message)
    {
        _launchError = message;
        OnPropertyChanged(nameof(LaunchStatus));
    }

    public void AddPinnedApplication(string path)
    {
        try
        {
            var normalizedPath = PinnedApplicationPathValidator.ValidateAndNormalize(path);
            _settingsService.Update(settings =>
            {
                if (settings.PinnedApplications.Any(application =>
                    string.Equals(application.ExecutablePath, normalizedPath, StringComparison.OrdinalIgnoreCase)))
                {
                    throw new InvalidOperationException("This application is already pinned.");
                }

                settings.PinnedApplications.Add(
                    new PinnedApplication(Path.GetFileNameWithoutExtension(normalizedPath), normalizedPath));
            });
            _launchError = null;
            OnPropertyChanged(nameof(LaunchStatus));
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or AggregateException or
                ArgumentException or InvalidOperationException)
        {
            ReportSettingsLaunchError($"Could not pin application: {exception.Message}");
        }
    }

    public void RemovePinnedApplication(string path)
    {
        UpdateSettings(settings => settings.PinnedApplications.RemoveAll(application =>
            string.Equals(application.ExecutablePath, path, StringComparison.OrdinalIgnoreCase)));
    }

    public void MovePinnedApplication(string path, int offset)
    {
        if (offset is not (-1 or 1))
        {
            throw new ArgumentOutOfRangeException(nameof(offset), "Pinned applications can move one position at a time.");
        }

        var index = _settings.PinnedApplications.FindIndex(application =>
            string.Equals(application.ExecutablePath, path, StringComparison.OrdinalIgnoreCase));
        var targetIndex = index + offset;
        if (index < 0 || targetIndex < 0 || targetIndex >= _settings.PinnedApplications.Count)
        {
            return;
        }

        UpdateSettings(settings =>
        {
            var currentIndex = settings.PinnedApplications.FindIndex(application =>
                string.Equals(application.ExecutablePath, path, StringComparison.OrdinalIgnoreCase));
            var newIndex = currentIndex + offset;
            if (currentIndex < 0 || newIndex < 0 || newIndex >= settings.PinnedApplications.Count)
            {
                return;
            }

            var application = settings.PinnedApplications[currentIndex];
            settings.PinnedApplications.RemoveAt(currentIndex);
            settings.PinnedApplications.Insert(newIndex, application);
        });
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _settingsService.SettingsChanged -= SettingsService_SettingsChanged;
        _islandService.StatusChanged -= IslandService_StatusChanged;
        var disposeErrors = new List<Exception>();
        if (_audioService is not null)
        {
            _audioService.VolumeChanged -= AudioService_VolumeChanged;
            try
            {
                _audioService.Dispose();
            }
            catch (Exception exception) when (
                exception is System.Runtime.InteropServices.ExternalException or AggregateException or
                    InvalidOperationException)
            {
                disposeErrors.Add(exception);
            }
        }

        try
        {
            _brightnessService?.Dispose();
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            disposeErrors.Add(exception);
        }

        if (disposeErrors.Count == 1)
        {
            throw disposeErrors[0];
        }

        if (disposeErrors.Count > 1)
        {
            throw new AggregateException("One or more system controls could not be released.", disposeErrors);
        }
    }

    private void UpdateSettings(Action<OrbitSettings> update)
    {
        try
        {
            _settingsService.Update(update);
            _settingsError = null;
            OnPropertyChanged(nameof(SettingsStatus));
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException or AggregateException or
                ArgumentException)
        {
            _settingsError = $"Could not save settings: {exception.Message}";
            OnPropertyChanged(nameof(SettingsStatus));
            NotifySettingsProperties();
        }
    }

    private void SettingsService_SettingsChanged(OrbitSettings settings)
    {
        if (_disposed)
        {
            return;
        }

        if (!_dispatcher.CheckAccess())
        {
            _dispatcher.BeginInvoke(() => SettingsService_SettingsChanged(settings));
            return;
        }

        _settings = settings;
        NotifySettingsProperties();
    }

    private void IslandService_StatusChanged(OrbitStatus status)
    {
        if (_disposed)
        {
            return;
        }

        if (!_dispatcher.CheckAccess())
        {
            _dispatcher.BeginInvoke(() => IslandService_StatusChanged(status));
            return;
        }

        _status = status;
        OnPropertyChanged(nameof(BatteryStatus));
    }

    private void AudioService_VolumeChanged(float volume)
    {
        void Update()
        {
            if (_disposed)
            {
                return;
            }

            _volume = volume * 100;
            OnPropertyChanged(nameof(Volume));
        }

        if (_dispatcher.CheckAccess())
        {
            Update();
        }
        else
        {
            _dispatcher.BeginInvoke(Update);
        }
    }

    private void NotifySettingsProperties()
    {
        OnPropertyChanged(nameof(StartWithWindows));
        OnPropertyChanged(nameof(EnableIsland));
        OnPropertyChanged(nameof(EnableControlCenter));
        OnPropertyChanged(nameof(EnableNotifications));
        OnPropertyChanged(nameof(EnableDock));
        OnPropertyChanged(nameof(EnableWidgets));
        OnPropertyChanged(nameof(DockAutoHide));
        OnPropertyChanged(nameof(DockPosition));
        OnPropertyChanged(nameof(DockMonitorDeviceName));
        OnPropertyChanged(nameof(WidgetMonitorDeviceName));
        OnPropertyChanged(nameof(PinnedApplications));
        OnPropertyChanged(nameof(CenterActivationShortcut));
        OnPropertyChanged(nameof(EnableAnimations));
        OnPropertyChanged(nameof(Theme));
        OnPropertyChanged(nameof(IslandPosition));
        OnPropertyChanged(nameof(IslandScale));
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public sealed record DockMonitorOption(string DeviceName, string DisplayName);
}
