using System.Windows;
using System.Windows.Threading;
using Orbit.Core.Models;
using Orbit.Core.Services;

namespace Orbit.App;

public partial class WidgetWindow : Window
{
    private readonly SettingsService _settingsService;
    private readonly IslandService _islandService;
    private readonly DispatcherTimer _timer;

    public WidgetWindow(SettingsService settingsService, IslandService islandService)
    {
        InitializeComponent();
        _settingsService = settingsService;
        _islandService = islandService;
        _settingsService.SettingsChanged += SettingsChanged;
        _islandService.StatusChanged += StatusChanged;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        _timer.Tick += (_, _) => Refresh();
        _timer.Start();
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Right - Width - 18;
        Top = workArea.Top + 620;
        ApplySettings(settingsService.Current);
        Refresh();
    }

    private void SettingsChanged(OrbitSettings settings)
    {
        if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(() => ApplySettings(settings)); return; }
        ApplySettings(settings);
    }

    private void ApplySettings(OrbitSettings settings)
    {
        if (settings.EnableWidgets) Show(); else Hide();
    }

    private void StatusChanged(OrbitStatus status)
    {
        if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(Refresh); return; }
        Refresh();
    }

    private void Refresh()
    {
        var status = _islandService.Status;
        TimeText.Text = DateTime.Now.ToString("h:mm tt");
        PowerText.Text = status.BatteryPercentage is int percentage
            ? $"{percentage}% · {(status.IsCharging ? "Charging" : status.IsOnAcPower == true ? "Connected to power" : "On battery")}"
            : "Battery information unavailable";
    }

    protected override void OnClosed(EventArgs e)
    {
        _timer.Stop();
        _settingsService.SettingsChanged -= SettingsChanged;
        _islandService.StatusChanged -= StatusChanged;
        base.OnClosed(e);
    }
}
