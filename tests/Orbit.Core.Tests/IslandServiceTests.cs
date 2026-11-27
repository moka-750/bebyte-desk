using Orbit.Core.Models;
using Orbit.Core.Services;
using Xunit;

namespace Orbit.Core.Tests;

public sealed class IslandServiceTests
{
    [Fact]
    public void ShowNotificationPublishesPreviewAndExpandsIsland()
    {
        var service = new IslandService();
        var notifications = new List<string>();
        service.StatusChanged += status => notifications.Add(status.Notification!.Title);

        service.ShowNotification("Build finished", "The local build succeeded.");

        Assert.True(service.Status.IsIslandExpanded);
        Assert.Equal("Build finished", service.Status.Notification!.Title);
        Assert.Equal(["Build finished"], notifications);
    }

    [Fact]
    public void BatteryUpdatesRejectOutOfRangeValues()
    {
        var service = new IslandService();

        Assert.Throws<ArgumentOutOfRangeException>(() => service.UpdateBattery(101, false));
        Assert.Null(service.Status.BatteryPercentage);
    }

    [Fact]
    public void BatteryUpdateIncludesChargingAndAcPowerState()
    {
        var service = new IslandService();

        service.UpdateBattery(64, isCharging: true, isOnAcPower: true);

        Assert.Equal(64, service.Status.BatteryPercentage);
        Assert.True(service.Status.IsCharging);
        Assert.True(service.Status.IsOnAcPower);
    }

    [Fact]
    public void ClearingNotificationDoesNotChangeExpandedState()
    {
        var service = new IslandService();
        service.ShowNotification("Update", "Completed");

        service.ClearNotification();

        Assert.Null(service.Status.Notification);
        Assert.True(service.Status.IsIslandExpanded);
    }

    [Fact]
    public void NotificationServiceMaintainsNewestFirstAndSupportsDismissAndClear()
    {
        var service = new NotificationService(maximumNotifications: 2);
        var first = service.Add("Build", "Started", NotificationCategory.Build);
        var second = service.Add("Battery", "Low", NotificationCategory.Battery);

        Assert.Equal(["Battery", "Build"], service.Notifications.Select(notification => notification.Title));
        Assert.True(service.Dismiss(second.Id!));
        Assert.Single(service.Notifications);

        service.Clear();
        Assert.Empty(service.Notifications);
    }
}
