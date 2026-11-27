using Orbit.Core.Models;

namespace Orbit.Core.Services;

public sealed class NotificationService
{
    private readonly object _sync = new();
    private readonly List<OrbitNotification> _notifications = new();
    private readonly int _maximumNotifications;

    public NotificationService(int maximumNotifications = 100)
    {
        if (maximumNotifications is < 1 or > 1000)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumNotifications));
        }

        _maximumNotifications = maximumNotifications;
    }

    public event Action<IReadOnlyList<OrbitNotification>>? NotificationsChanged;

    public IReadOnlyList<OrbitNotification> Notifications
    {
        get
        {
            lock (_sync)
            {
                return _notifications.ToArray();
            }
        }
    }

    public OrbitNotification Add(
        string title,
        string message,
        NotificationCategory category = NotificationCategory.General)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(message);

        var notification = new OrbitNotification(
            title,
            message,
            DateTimeOffset.Now,
            category,
            Guid.NewGuid().ToString("N"));

        IReadOnlyList<OrbitNotification> snapshot;
        lock (_sync)
        {
            _notifications.Insert(0, notification);
            if (_notifications.Count > _maximumNotifications)
            {
                _notifications.RemoveRange(_maximumNotifications, _notifications.Count - _maximumNotifications);
            }

            snapshot = _notifications.ToArray();
        }

        NotificationsChanged?.Invoke(snapshot);
        return notification;
    }

    public OrbitNotification? AddIfEnabled(
        bool isEnabled,
        string title,
        string message,
        NotificationCategory category = NotificationCategory.General)
    {
        return isEnabled ? Add(title, message, category) : null;
    }

    public bool Dismiss(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        bool removed;
        IReadOnlyList<OrbitNotification> snapshot;
        lock (_sync)
        {
            removed = _notifications.RemoveAll(notification => notification.Id == id) > 0;
            snapshot = _notifications.ToArray();
        }

        if (removed)
        {
            NotificationsChanged?.Invoke(snapshot);
        }

        return removed;
    }

    public void Clear()
    {
        lock (_sync)
        {
            if (_notifications.Count == 0)
            {
                return;
            }

            _notifications.Clear();
        }

        NotificationsChanged?.Invoke(Array.Empty<OrbitNotification>());
    }
}
