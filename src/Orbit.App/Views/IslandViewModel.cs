using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Win32;
using System.Windows.Threading;
using Orbit.Core.Models;
using Orbit.Core.Services;

namespace Orbit.App.Views;

public sealed class IslandViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly IslandService _islandService;
    private readonly SettingsService _settingsService;
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _clockTimer;
    private OrbitStatus _status;
    private OrbitSettings _settings;
    private bool _disposed;
    private bool _isActive;

    public IslandViewModel(IslandService islandService, SettingsService settingsService)
    {
        _islandService = islandService;
        _settingsService = settingsService;
        _dispatcher = Dispatcher.CurrentDispatcher;
        _status = islandService.Status;
        _settings = settingsService.Current;

        _settingsService.SettingsChanged += SettingsService_SettingsChanged;

        _clockTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeUntilNextMinute()
        };
        _clockTimer.Tick += ClockTimer_Tick;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public OrbitSettings Settings => _settings;
    public bool IsExpanded => _status.IsIslandExpanded;
    public bool AnimationsEnabled => _settings.EnableAnimations;
    public double Scale => _settings.IslandScale;
    public string ExpandLabel => IsExpanded ? "−" : "+";
    public string ExpandButtonAutomationName => IsExpanded
        ? "Collapse Orbit Island"
        : "Expand Orbit Island";
    public string TimeText => _status.CurrentTime.ToLocalTime().ToString("h:mm");
    public string DateText => _status.CurrentTime.ToLocalTime().ToString("dddd, d MMMM");
    public string BatteryText => _status.BatteryPercentage is int percentage ? $"{percentage}%" : "--%";
    public string PowerText => _status.BatteryPercentage is null
        ? "Battery information unavailable"
        : _status.IsCharging
            ? $"Charging · {BatteryText}"
            : _status.IsOnAcPower switch
            {
                true => $"Connected to power · {BatteryText}",
                false => $"On battery · {BatteryText}",
                _ => $"Battery · {BatteryText}"
            };
    public string NotificationTitle => _settings.EnableNotifications
        ? _status.Notification?.Title ?? "No Orbit notifications"
        : "Notifications are disabled";
    public string NotificationMessage => _settings.EnableNotifications
        ? _status.Notification?.Message ?? "Orbit notification previews appear here"
        : "Enable notifications in Orbit settings";

    public void ToggleExpanded()
    {
        _islandService.ToggleExpanded();
    }

    public void SetActive(bool isActive)
    {
        if (!_dispatcher.CheckAccess())
        {
            _dispatcher.BeginInvoke(() => SetActive(isActive));
            return;
        }

        if (_disposed || _isActive == isActive)
        {
            return;
        }

        _isActive = isActive;
        if (_isActive)
        {
            _settings = _settingsService.Current;
            _status = _islandService.Status;
            _islandService.StatusChanged += IslandService_StatusChanged;
            SystemEvents.TimeChanged += SystemEvents_TimeChanged;
            OnPropertyChanged(nameof(Settings));
            OnPropertyChanged(nameof(AnimationsEnabled));
            OnPropertyChanged(nameof(Scale));
            OnPropertyChanged(nameof(IsExpanded));
            OnPropertyChanged(nameof(ExpandLabel));
            OnPropertyChanged(nameof(ExpandButtonAutomationName));
            OnPropertyChanged(nameof(TimeText));
            OnPropertyChanged(nameof(DateText));
            OnPropertyChanged(nameof(BatteryText));
            OnPropertyChanged(nameof(PowerText));
            OnPropertyChanged(nameof(NotificationTitle));
            OnPropertyChanged(nameof(NotificationMessage));
            RefreshClock();
        }
        else
        {
            _clockTimer.Stop();
            SystemEvents.TimeChanged -= SystemEvents_TimeChanged;
            _islandService.StatusChanged -= IslandService_StatusChanged;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _clockTimer.Stop();
        _clockTimer.Tick -= ClockTimer_Tick;
        SystemEvents.TimeChanged -= SystemEvents_TimeChanged;
        _islandService.StatusChanged -= IslandService_StatusChanged;
        _settingsService.SettingsChanged -= SettingsService_SettingsChanged;
    }

    private void IslandService_StatusChanged(OrbitStatus status)
    {
        if (_disposed || !_isActive)
        {
            return;
        }

        if (!_dispatcher.CheckAccess())
        {
            _dispatcher.BeginInvoke(() => IslandService_StatusChanged(status));
            return;
        }

        _status = status;
        OnPropertyChanged(nameof(IsExpanded));
        OnPropertyChanged(nameof(ExpandLabel));
        OnPropertyChanged(nameof(ExpandButtonAutomationName));
        OnPropertyChanged(nameof(TimeText));
        OnPropertyChanged(nameof(DateText));
        OnPropertyChanged(nameof(BatteryText));
        OnPropertyChanged(nameof(PowerText));
        OnPropertyChanged(nameof(NotificationTitle));
        OnPropertyChanged(nameof(NotificationMessage));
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
        OnPropertyChanged(nameof(Settings));
        OnPropertyChanged(nameof(AnimationsEnabled));
        OnPropertyChanged(nameof(Scale));
        OnPropertyChanged(nameof(NotificationTitle));
        OnPropertyChanged(nameof(NotificationMessage));
    }

    private void ClockTimer_Tick(object? sender, EventArgs e)
    {
        RefreshClock();
    }

    private void SystemEvents_TimeChanged(object? sender, EventArgs e)
    {
        if (_dispatcher.CheckAccess())
        {
            RefreshClock();
        }
        else
        {
            _dispatcher.BeginInvoke(RefreshClock);
        }
    }

    private void RefreshClock()
    {
        if (_disposed || !_isActive)
        {
            return;
        }

        _clockTimer.Stop();
        _islandService.UpdateTime();
        _clockTimer.Interval = TimeUntilNextMinute();
        _clockTimer.Start();
    }

    private static TimeSpan TimeUntilNextMinute()
    {
        var now = DateTime.Now;
        var nextMinute = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0)
            .AddMinutes(1);
        return nextMinute - now;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
