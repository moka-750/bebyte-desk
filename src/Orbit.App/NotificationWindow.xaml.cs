using System.Collections.ObjectModel;
using System.Windows;
using Orbit.Core.Models;
using Orbit.Core.Services;

namespace Orbit.App;

public partial class NotificationWindow : Window
{
    private readonly NotificationService _service;
    private readonly ObservableCollection<NotificationViewItem> _items = new();

    public NotificationWindow(NotificationService service)
    {
        InitializeComponent();
        _service = service;
        NotificationList.ItemsSource = _items;
        _service.NotificationsChanged += Service_NotificationsChanged;
        Refresh(_service.Notifications);
    }

    private void Clear_Click(object sender, RoutedEventArgs e) => _service.Clear();

    private void Service_NotificationsChanged(IReadOnlyList<OrbitNotification> notifications)
    {
        if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(() => Refresh(notifications)); return; }
        Refresh(notifications);
    }

    private void Refresh(IReadOnlyList<OrbitNotification> notifications)
    {
        _items.Clear();
        foreach (var notification in notifications)
        {
            _items.Add(new NotificationViewItem
            {
                Title = notification.Title,
                Message = notification.Message,
                Category = notification.Category.ToString(),
                TimeText = notification.ReceivedAt.ToLocalTime().ToString("g")
            });
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _service.NotificationsChanged -= Service_NotificationsChanged;
        base.OnClosed(e);
    }

    private sealed class NotificationViewItem
    {
        public string Title { get; init; } = string.Empty;
        public string Message { get; init; } = string.Empty;
        public string Category { get; init; } = string.Empty;
        public string TimeText { get; init; } = string.Empty;
    }
}
