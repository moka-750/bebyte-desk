using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.ComponentModel;
using Orbit.App.Views;
using Orbit.Core.Models;
using Orbit.Core.Services;

namespace Orbit.App;

public partial class MainWindow : Window
{
    private readonly IslandViewModel _viewModel;
    private bool _allowClose;

    public MainWindow(IslandService islandService, SettingsService settingsService)
    {
        InitializeComponent();
        _viewModel = new IslandViewModel(islandService, settingsService);
        DataContext = _viewModel;
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;
        Closing += MainWindow_Closing;
        Closed += (_, _) =>
        {
            _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
            _viewModel.Dispose();
        };
        ApplySettings(settingsService.Current);
        ApplyExpandedState(islandService.Status.IsIslandExpanded, animate: false);
    }

    private void ToggleExpanded_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.ToggleExpanded();
    }

    public void RefreshPosition()
    {
        ApplySettings(_viewModel.Settings);
    }

    public void CloseForShutdown()
    {
        _allowClose = true;
        Close();
    }

    private void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (_allowClose)
        {
            return;
        }

        e.Cancel = true;
        Hide();
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IslandViewModel.IsExpanded))
        {
            ApplyExpandedState(_viewModel.IsExpanded, _viewModel.AnimationsEnabled);
        }
        else if (e.PropertyName == nameof(IslandViewModel.Scale))
        {
            ApplySettings(_viewModel.Settings);
        }
        else if (e.PropertyName == nameof(IslandViewModel.Settings))
        {
            ApplySettings(_viewModel.Settings);
        }
    }

    private void ApplySettings(OrbitSettings settings)
    {
        var scale = settings.IslandScale;
        IslandSurface.LayoutTransform = new ScaleTransform(scale, scale);
        Width = 430 * scale;
        Height = (_viewModel.IsExpanded ? 260 : 92) * scale;

        IslandBorder.Background = settings.Theme == OrbitTheme.Dark
            ? new SolidColorBrush(System.Windows.Media.Color.FromArgb(237, 17, 20, 25))
            : new SolidColorBrush(System.Windows.Media.Color.FromArgb(244, 241, 243, 247));
        IslandBorder.BorderBrush = settings.Theme == OrbitTheme.Dark
            ? new SolidColorBrush(System.Windows.Media.Color.FromArgb(66, 255, 255, 255))
            : new SolidColorBrush(System.Windows.Media.Color.FromArgb(180, 90, 97, 108));
        HeaderTimeText.Foreground = settings.Theme == OrbitTheme.Dark
            ? System.Windows.Media.Brushes.White
            : new SolidColorBrush(System.Windows.Media.Color.FromRgb(28, 32, 38));
        HeaderBatteryText.Foreground = settings.Theme == OrbitTheme.Dark
            ? new SolidColorBrush(System.Windows.Media.Color.FromRgb(197, 202, 209))
            : new SolidColorBrush(System.Windows.Media.Color.FromRgb(63, 70, 79));
        ExpandedDateText.Foreground = HeaderTimeText.Foreground;
        ExpandedTimeText.Foreground = HeaderTimeText.Foreground;
        ExpandedPowerText.Foreground = HeaderBatteryText.Foreground;

        var workArea = SystemParameters.WorkArea;
        Left = settings.IslandPosition switch
        {
            IslandPosition.TopLeft => workArea.Left + 18,
            IslandPosition.TopRight => workArea.Right - Width - 18,
            _ => workArea.Left + (workArea.Width - Width) / 2
        };
        Top = workArea.Top + 8;
    }

    private void ApplyExpandedState(bool isExpanded, bool animate)
    {
        var targetHeight = (isExpanded ? 260 : 92) * _viewModel.Scale;
        if (!animate || !_viewModel.AnimationsEnabled)
        {
            BeginAnimation(HeightProperty, null);
            Height = targetHeight;
            ApplySettings(_viewModel.Settings);
            return;
        }

        var animation = new DoubleAnimation
        {
            To = targetHeight,
            Duration = TimeSpan.FromMilliseconds(190),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
        };
        BeginAnimation(HeightProperty, animation, HandoffBehavior.SnapshotAndReplace);
        ApplySettings(_viewModel.Settings);
    }
}
