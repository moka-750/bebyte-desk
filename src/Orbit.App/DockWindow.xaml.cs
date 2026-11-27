using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using Orbit.Core.Models;
using Orbit.Core.Services;

namespace Orbit.App;

public partial class DockWindow : Window
{
    private readonly SettingsService _settingsService;
    private bool _allowAutoHide = true;

    public DockWindow(SettingsService settingsService)
    {
        InitializeComponent();
        _settingsService = settingsService;
        _settingsService.SettingsChanged += SettingsChanged;
        SystemEvents.DisplaySettingsChanged += DisplaySettingsChanged;
        MouseEnter += (_, _) => { if (_allowAutoHide) Show(); };
        ApplySettings(settingsService.Current);
    }

    private void SettingsChanged(OrbitSettings settings)
    {
        if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(() => ApplySettings(settings)); return; }
        ApplySettings(settings);
    }

    private void ApplySettings(OrbitSettings settings)
    {
        if (!settings.EnableDock)
        {
            Hide();
            return;
        }

        DockItems.ItemsSource = settings.PinnedApplications;
        _allowAutoHide = settings.DockAutoHide;
        var workArea = SystemParameters.WorkArea;
        DockSurface.LayoutTransform = settings.DockPosition == DockPosition.Left || settings.DockPosition == DockPosition.Right
            ? new RotateTransform(0)
            : Transform.Identity;

        if (settings.DockPosition == DockPosition.Left)
        {
            Width = 84;
            Height = Math.Max(84, settings.PinnedApplications.Count * 66 + 16);
            Left = workArea.Left + 8;
            Top = workArea.Top + (workArea.Height - Height) / 2;
        }
        else if (settings.DockPosition == DockPosition.Right)
        {
            Width = 84;
            Height = Math.Max(84, settings.PinnedApplications.Count * 66 + 16);
            Left = workArea.Right - Width - 8;
            Top = workArea.Top + (workArea.Height - Height) / 2;
        }
        else
        {
            Width = Math.Max(520, settings.PinnedApplications.Count * 66 + 120);
            Height = 84;
            Left = workArea.Left + (workArea.Width - Width) / 2;
            Top = workArea.Bottom - Height - 8;
        }

        Show();
    }

    private void DisplaySettingsChanged(object? sender, EventArgs e)
    {
        if (Dispatcher.CheckAccess()) ApplySettings(_settingsService.Current);
        else Dispatcher.BeginInvoke(() => ApplySettings(_settingsService.Current));
    }

    private void PinnedApp_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string path })
        {
            try
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Win32Exception exception)
            {
                System.Windows.MessageBox.Show($"The application could not be launched.{Environment.NewLine}{exception.Message}",
                    "Orbit Desktop", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (InvalidOperationException exception)
            {
                System.Windows.MessageBox.Show($"The application could not be launched.{Environment.NewLine}{exception.Message}",
                    "Orbit Desktop", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _settingsService.SettingsChanged -= SettingsChanged;
        SystemEvents.DisplaySettingsChanged -= DisplaySettingsChanged;
        base.OnClosed(e);
    }
}
