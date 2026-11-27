using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Win32;
using Orbit.App.Integrations;
using Orbit.App.Views;
using Orbit.Core.Services;

namespace Orbit.App;

public partial class ControlCenterWindow : Window
{
    private readonly ControlCenterViewModel _viewModel;
    private readonly Action _exitOrbit;

    public ControlCenterWindow(SettingsService settingsService, IslandService islandService, Action exitOrbit)
    {
        InitializeComponent();
        _exitOrbit = exitOrbit;

        WindowsAudioService? audioService = null;
        WindowsBrightnessService? brightnessService = null;
        string? audioError = null;
        string? brightnessError = null;
        try
        {
            audioService = new WindowsAudioService();
        }
        catch (ExternalException exception)
        {
            audioError = exception.Message;
        }

        try
        {
            brightnessService = new WindowsBrightnessService();
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            brightnessError = exception.Message;
        }
        catch (AggregateException exception)
        {
            brightnessError = exception.Message;
        }

        try
        {
            _viewModel = new ControlCenterViewModel(
                settingsService,
                islandService,
                audioService,
                brightnessService,
                audioError,
                brightnessError);
        }
        catch (Exception initializationError)
        {
            var cleanupErrors = new List<Exception> { initializationError };
            TryDispose(audioService, cleanupErrors);
            TryDispose(brightnessService, cleanupErrors);
            if (cleanupErrors.Count > 1)
            {
                throw new AggregateException("Control Center initialization and cleanup both failed.", cleanupErrors);
            }

            throw;
        }

        DataContext = _viewModel;
        Closed += (_, _) => DisposeControls();
    }

    private void Header_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ButtonState == System.Windows.Input.MouseButtonState.Pressed &&
            e.OriginalSource is System.Windows.Controls.TextBlock)
        {
            DragMove();
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void BrightnessSlider_MouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        _viewModel.Brightness = BrightnessSlider.Value;
    }

    private void BrightnessSlider_KeyUp(object sender, System.Windows.Input.KeyEventArgs e)
    {
        _viewModel.Brightness = BrightnessSlider.Value;
    }

    private void IslandScaleSlider_MouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        _viewModel.IslandScale = IslandScaleSlider.Value;
    }

    private void IslandScaleSlider_KeyUp(object sender, System.Windows.Input.KeyEventArgs e)
    {
        _viewModel.IslandScale = IslandScaleSlider.Value;
    }

    private void OpenWindowsSettings_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string uri })
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            _viewModel.ReportSettingsLaunchError(exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            _viewModel.ReportSettingsLaunchError(exception.Message);
        }
    }

    private void AddPinnedApplication_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            CheckFileExists = true,
            Multiselect = false,
            Filter = "Applications and shortcuts (*.exe;*.lnk)|*.exe;*.lnk"
        };
        if (dialog.ShowDialog(this) == true)
        {
            _viewModel.AddPinnedApplication(dialog.FileName);
        }
    }

    private void RemovePinnedApplication_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string path })
        {
            _viewModel.RemovePinnedApplication(path);
        }
    }

    private void MovePinnedApplicationUp_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string path })
        {
            _viewModel.MovePinnedApplication(path, -1);
        }
    }

    private void MovePinnedApplicationDown_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string path })
        {
            _viewModel.MovePinnedApplication(path, 1);
        }
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        _exitOrbit();
    }

    private void DisposeControls()
    {
        try
        {
            _viewModel.Dispose();
        }
        catch (ExternalException exception)
        {
            ShowCleanupError(exception);
        }
        catch (AggregateException exception)
        {
            ShowCleanupError(exception);
        }
        catch (InvalidOperationException exception)
        {
            ShowCleanupError(exception);
        }
    }

    private static void ShowCleanupError(Exception exception)
    {
        System.Windows.MessageBox.Show(
            $"A system control did not close cleanly.{Environment.NewLine}{exception.Message}",
            "Orbit Desktop",
            System.Windows.MessageBoxButton.OK,
            System.Windows.MessageBoxImage.Warning);
    }

    private static void TryDispose(IDisposable? resource, ICollection<Exception> errors)
    {
        try
        {
            resource?.Dispose();
        }
        catch (Exception exception) when (
            exception is ExternalException or AggregateException or InvalidOperationException)
        {
            errors.Add(exception);
        }
    }
}
