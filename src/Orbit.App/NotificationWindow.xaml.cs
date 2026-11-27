using System.Collections.ObjectModel;
using System.Windows;
using Orbit.Core.Models;
using Orbit.Core.Services;

namespace Orbit.App;

public partial class NotificationWindow : Window
{
    private readonly NotificationService _service;
    private readonly ObservableCollection<NotificationViewItem> _items = new();
    private bool _isClosed;

    public NotificationWindow(NotificationService service)
    {
        InitializeComponent();
        _service = service;
        NotificationList.ItemsSource = _items;
        _service.NotificationsChanged += Service_NotificationsChanged;
        try
        {
            Refresh(_service.Notifications);
        }
        catch
        {
            _service.NotificationsChanged -= Service_NotificationsChanged;
            throw;
        }
    }

    private void Clear_Click(object sender, RoutedEventArgs e) => _service.Clear();

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Dismiss_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string id })
        {
            _service.Dismiss(id);
        }
    }

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Escape)
        {
            Close();
        }
    }

    private void Service_NotificationsChanged(IReadOnlyList<OrbitNotification> notifications)
    {
        if (_isClosed) return;
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (!_isClosed) Refresh(notifications);
            });
            return;
        }

        Refresh(notifications);
    }

    private void Refresh(IReadOnlyList<OrbitNotification> notifications)
    {
        if (_isClosed) return;
        _items.Clear();
        foreach (var notification in notifications)
        {
            _items.Add(new NotificationViewItem
            {
                Id = notification.Id ?? string.Empty,
                Title = notification.Title,
                Message = notification.Message,
                Category = notification.Category.ToString(),
                TimeText = notification.ReceivedAt.ToLocalTime().ToString("g")
            });
        }

        EmptyState.Visibility = _items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    protected override void OnClosed(EventArgs e)
    {
        _isClosed = true;
        _service.NotificationsChanged -= Service_NotificationsChanged;
        base.OnClosed(e);
    }

    private sealed class NotificationViewItem
    {
        public string Id { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public string Message { get; init; } = string.Empty;
        public string Category { get; init; } = string.Empty;
        public string TimeText { get; init; } = string.Empty;
    }
}
