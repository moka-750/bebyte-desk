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
    private double _renderScale = 1;

    public MainWindow(IslandService islandService, SettingsService settingsService)
    {
        InitializeComponent();
        _viewModel = new IslandViewModel(islandService, settingsService);
        DataContext = _viewModel;
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;
        IsVisibleChanged += MainWindow_IsVisibleChanged;
        Closing += MainWindow_Closing;
        Closed += (_, _) =>
        {
            IsVisibleChanged -= MainWindow_IsVisibleChanged;
            _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
            _viewModel.Dispose();
        };
        try
        {
            ApplySettings(settingsService.Current);
            ApplyExpandedState(islandService.Status.IsIslandExpanded, animate: false);
        }
        catch
        {
            IsVisibleChanged -= MainWindow_IsVisibleChanged;
            _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
            _viewModel.Dispose();
            throw;
        }
    }

    private void ToggleExpanded_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.ToggleExpanded();
    }

    public void RefreshPosition()
    {
        ApplyExpandedState(_viewModel.IsExpanded, animate: false);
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

    private void MainWindow_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        _viewModel.SetActive(IsVisible);
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IslandViewModel.IsExpanded))
        {
            ApplyExpandedState(_viewModel.IsExpanded, _viewModel.AnimationsEnabled);
        }
        else if (e.PropertyName == nameof(IslandViewModel.Scale))
        {
            ApplyExpandedState(_viewModel.IsExpanded, animate: false);
        }
        else if (e.PropertyName == nameof(IslandViewModel.Settings))
        {
            ApplySettings(_viewModel.Settings);
        }
    }

    private void ApplySettings(OrbitSettings settings, bool setHeight = true)
    {
        var workArea = SystemParameters.WorkArea;
        var placement = IslandPlacementCalculator.Calculate(
            workArea.Left,
            workArea.Top,
            workArea.Width,
            workArea.Height,
            settings.IslandScale,
            _viewModel.IsExpanded,
            settings.IslandPosition);
        _renderScale = placement.Scale;
        IslandSurface.LayoutTransform = new ScaleTransform(_renderScale, _renderScale);
        Width = placement.Width;
        if (setHeight)
        {
            Height = placement.Height;
        }

        Left = placement.Left;
        Top = placement.Top;
    }

    private void ApplyExpandedState(bool isExpanded, bool animate)
    {
        ApplySettings(_viewModel.Settings, setHeight: false);
        var targetHeight = (isExpanded ? 260 : 92) * _renderScale;
        if (!animate || !_viewModel.AnimationsEnabled)
        {
            BeginAnimation(HeightProperty, null);
            Height = targetHeight;
            return;
        }

        var animation = new DoubleAnimation
        {
            To = targetHeight,
            Duration = TimeSpan.FromMilliseconds(190),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
        };
        BeginAnimation(HeightProperty, animation, HandoffBehavior.SnapshotAndReplace);
    }
}
