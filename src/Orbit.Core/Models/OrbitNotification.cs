namespace Orbit.Core.Models;

public enum NotificationCategory
{
    General,
    System,
    Battery,
    Build,
    Application
}

public sealed record OrbitNotification(
    string Title,
    string Message,
    DateTimeOffset ReceivedAt,
    NotificationCategory Category = NotificationCategory.General,
    string? Id = null);
