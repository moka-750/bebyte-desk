using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Orbit.Core.Models;
using Orbit.Core.Services;
using Forms = System.Windows.Forms;
using WpfMouseEventArgs = System.Windows.Input.MouseEventArgs;

namespace Orbit.App;

public partial class DockWindow : Window
{
    private readonly SettingsService _settingsService;
    private readonly DispatcherTimer _hideTimer;
    private DockPlacement _placement;
    private Rect _workArea;
    private Forms.Screen? _screen;
    private bool _autoHide;
    private bool _enabled;
    private bool _displayEventsActive;
    private bool _isHidden;
    private bool _isClosed;
    private DockPosition _position;
    private const double RevealSize = 4;

    public DockWindow(SettingsService settingsService)
    {
        InitializeComponent();
        _settingsService = settingsService;
        _hideTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _hideTimer.Tick += HideTimer_Tick;
        new WindowInteropHelper(this).EnsureHandle();
        _settingsService.SettingsChanged += SettingsChanged;
        try
        {
            ApplySettings(settingsService.Current);
        }
        catch
        {
            _settingsService.SettingsChanged -= SettingsChanged;
            DeactivateDisplayEvents();
            _hideTimer.Stop();
            _hideTimer.Tick -= HideTimer_Tick;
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
        if (!settings.EnableDock)
        {
            _enabled = false;
            _hideTimer.Stop();
            DeactivateDisplayEvents();
            Hide();
            return;
        }

        _enabled = true;
        DockItems.ItemsSource = settings.PinnedApplications;
        _position = settings.DockPosition;
        _autoHide = settings.DockAutoHide;
        _screen = SelectScreen(settings.DockMonitorDeviceName);
        DockItems.ItemsPanel = (ItemsPanelTemplate)FindResource(
            _position is DockPosition.Left or DockPosition.Right
                ? "VerticalDockItemsPanel"
                : "HorizontalDockItemsPanel");
        UpdatePlacement();
        ActivateDisplayEvents();
        _isHidden = _autoHide;
        ApplyVisibilityPosition();
        Show();
    }

    private Forms.Screen SelectScreen(string? deviceName)
    {
        var screens = Forms.Screen.AllScreens;
        if (deviceName is not null)
        {
            var selected = screens.FirstOrDefault(screen =>
                string.Equals(screen.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase));
            if (selected is not null)
            {
                return selected;
            }
        }

        return Forms.Screen.PrimaryScreen
            ?? screens.FirstOrDefault()
            ?? throw new InvalidOperationException("No display is available for the Orbit Dock.");
    }

    private void UpdatePlacement()
    {
        var screen = _screen ?? throw new InvalidOperationException("The Dock display has not been selected.");
        var area = screen.WorkingArea;
        var toDip = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformFromDevice
            ?? Matrix.Identity;
        var topLeft = toDip.Transform(new System.Windows.Point(area.Left, area.Top));
        var bottomRight = toDip.Transform(new System.Windows.Point(area.Right, area.Bottom));
        _workArea = new Rect(topLeft, bottomRight);
        _placement = DockPlacementCalculator.Calculate(
            _workArea.Left,
            _workArea.Top,
            _workArea.Width,
            _workArea.Height,
            _settingsService.Current.PinnedApplications.Count,
            _position);

        Width = _placement.Width;
        Height = _placement.Height;
    }

    private void ApplyVisibilityPosition()
    {
        Left = _placement.Left;
        Top = _placement.Top;
        if (_isHidden && _autoHide)
        {
            switch (_position)
            {
                case DockPosition.Bottom:
                    Top = _workArea.Bottom - RevealSize;
                    break;
                case DockPosition.Left:
                    Left = _workArea.Left - Width + RevealSize;
                    break;
                case DockPosition.Right:
                    Left = _workArea.Right - RevealSize;
                    break;
            }
        }
    }

    private void Dock_MouseEnter(object sender, WpfMouseEventArgs e)
    {
        _hideTimer.Stop();
        if (_enabled && _autoHide && _isHidden)
        {
            _isHidden = false;
            ApplyVisibilityPosition();
        }
    }

    private void Dock_MouseLeave(object sender, WpfMouseEventArgs e)
    {
        if (_enabled && _autoHide && !_isHidden)
        {
            _hideTimer.Stop();
            _hideTimer.Start();
        }
    }

    private void HideTimer_Tick(object? sender, EventArgs e)
    {
        _hideTimer.Stop();
        if (!_enabled || !_autoHide || IsMouseOver)
        {
            return;
        }

        _isHidden = true;
        ApplyVisibilityPosition();
    }

    private void DisplaySettingsChanged(object? sender, EventArgs e)
    {
        if (_isClosed) return;
        if (Dispatcher.CheckAccess())
        {
            ApplySettings(_settingsService.Current);
        }
        else
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (!_isClosed) ApplySettings(_settingsService.Current);
            });
        }
    }

    private void ActivateDisplayEvents()
    {
        if (_displayEventsActive)
        {
            return;
        }

        SystemEvents.DisplaySettingsChanged += DisplaySettingsChanged;
        _displayEventsActive = true;
    }

    private void DeactivateDisplayEvents()
    {
        if (!_displayEventsActive)
        {
            return;
        }

        SystemEvents.DisplaySettingsChanged -= DisplaySettingsChanged;
        _displayEventsActive = false;
    }

    private void PinnedApp_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string path })
        {
            try
            {
                var validatedPath = PinnedApplicationPathValidator.ValidateAndNormalize(path);
                var useShellExecute = string.Equals(
                    Path.GetExtension(validatedPath),
                    ".lnk",
                    StringComparison.OrdinalIgnoreCase);
                Process.Start(new ProcessStartInfo(validatedPath) { UseShellExecute = useShellExecute });
            }
            catch (Exception exception) when (
                exception is System.ComponentModel.Win32Exception or InvalidOperationException or
                    IOException or UnauthorizedAccessException or ArgumentException)
            {
                System.Windows.MessageBox.Show($"The application could not be launched.{Environment.NewLine}{exception.Message}",
                    "Orbit Desktop", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _isClosed = true;
        _enabled = false;
        _settingsService.SettingsChanged -= SettingsChanged;
        DeactivateDisplayEvents();
        _hideTimer.Stop();
        _hideTimer.Tick -= HideTimer_Tick;
        base.OnClosed(e);
    }
}
