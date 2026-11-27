using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using Orbit.Core.Models;
using Orbit.Core.Services;
using Forms = System.Windows.Forms;

namespace Orbit.App;

public partial class WidgetWindow : Window
{
    private readonly SettingsService _settingsService;
    private readonly IslandService _islandService;
    private readonly DispatcherTimer _timer;
    private bool _resourcesActive;
    private bool _isClosed;

    public WidgetWindow(SettingsService settingsService, IslandService islandService)
    {
        InitializeComponent();
        _settingsService = settingsService;
        _islandService = islandService;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        _timer.Tick += Timer_Tick;
        new WindowInteropHelper(this).EnsureHandle();
        _settingsService.SettingsChanged += SettingsChanged;
        try
        {
            ApplySettings(settingsService.Current);
        }
        catch
        {
            _settingsService.SettingsChanged -= SettingsChanged;
            DeactivateResources();
            _timer.Stop();
            _timer.Tick -= Timer_Tick;
            throw;
        }
    }

    private void SettingsChanged(OrbitSettings settings)
    {
        if (_isClosed) return;
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (!_isClosed) ApplySettings(settings);
            });
            return;
        }

        ApplySettings(settings);
    }

    private void ApplySettings(OrbitSettings settings)
    {
        if (!settings.EnableWidgets)
        {
            DeactivateResources();
            Hide();
            return;
        }

        PositionOnScreen(settings.WidgetMonitorDeviceName);
        if (!_resourcesActive)
        {
            _resourcesActive = true;
            _islandService.StatusChanged += StatusChanged;
            SystemEvents.DisplaySettingsChanged += DisplaySettingsChanged;
            _timer.Start();
        }

        Refresh();
        Show();
    }

    private void PositionOnScreen(string? deviceName)
    {
        var screens = Forms.Screen.AllScreens;
        var screen = deviceName is null
            ? Forms.Screen.PrimaryScreen
            : screens.FirstOrDefault(candidate =>
                string.Equals(candidate.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase));
        screen ??= Forms.Screen.PrimaryScreen ?? screens.FirstOrDefault();
        if (screen is null)
        {
            throw new InvalidOperationException("No display is available for Orbit Widgets.");
        }

        var bounds = screen.WorkingArea;
        var toDip = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformFromDevice
            ?? System.Windows.Media.Matrix.Identity;
        var topLeft = toDip.Transform(new System.Windows.Point(bounds.Left, bounds.Top));
        var bottomRight = toDip.Transform(new System.Windows.Point(bounds.Right, bounds.Bottom));
        var workArea = new Rect(topLeft, bottomRight);
        var placement = WidgetPlacementCalculator.Calculate(
            workArea.Left,
            workArea.Top,
            workArea.Width,
            workArea.Height,
            300,
            180);
        Width = placement.Width;
        Height = placement.Height;
        Left = placement.Left;
        Top = placement.Top;
    }

    private void StatusChanged(OrbitStatus status)
    {
        if (_isClosed) return;
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (!_isClosed) Refresh();
            });
            return;
        }

        Refresh();
    }

    private void Timer_Tick(object? sender, EventArgs e) => Refresh();

    private void DisplaySettingsChanged(object? sender, EventArgs e)
    {
        void UpdatePosition()
        {
            if (!_isClosed && _resourcesActive)
            {
                PositionOnScreen(_settingsService.Current.WidgetMonitorDeviceName);
            }
        }

        if (_isClosed) return;
        if (Dispatcher.CheckAccess()) UpdatePosition();
        else Dispatcher.BeginInvoke(UpdatePosition);
    }

    private void DeactivateResources()
    {
        if (!_resourcesActive)
        {
            return;
        }

        _resourcesActive = false;
        _timer.Stop();
        _islandService.StatusChanged -= StatusChanged;
        SystemEvents.DisplaySettingsChanged -= DisplaySettingsChanged;
    }

    private void Refresh()
    {
        if (_isClosed) return;
        var status = _islandService.Status;
        TimeText.Text = DateTime.Now.ToString("h:mm tt");
        if (status.BatteryPercentage is not int percentage)
        {
            PowerText.Text = "Battery information unavailable";
            return;
        }

        var powerState = status.IsCharging
            ? "Charging"
            : status.IsOnAcPower switch
            {
                true => "Connected to power",
                false => "On battery",
                _ => "Power state unknown"
            };
        PowerText.Text = $"{percentage}% · {powerState}";
    }

    protected override void OnClosed(EventArgs e)
    {
        _isClosed = true;
        _timer.Stop();
        _timer.Tick -= Timer_Tick;
        _settingsService.SettingsChanged -= SettingsChanged;
        DeactivateResources();
        base.OnClosed(e);
    }
}
