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

    [Fact]
    public void NotificationServiceDoesNotPublishWhenDisabled()
    {
        var service = new NotificationService();
        var changeCount = 0;
        service.NotificationsChanged += _ => changeCount++;

        var result = service.AddIfEnabled(
            isEnabled: false,
            "Hidden",
            "Notifications are disabled.");

        Assert.Null(result);
        Assert.Empty(service.Notifications);
        Assert.Equal(0, changeCount);
    }

    [Fact]
    public void NotificationServicePublishesWhenEnabledAndDismissesById()
    {
        var service = new NotificationService();
        var changeCount = 0;
        service.NotificationsChanged += _ => changeCount++;

        var added = service.AddIfEnabled(
            isEnabled: true,
            "Visible",
            "Notifications are enabled.");

        Assert.NotNull(added);
        Assert.Single(service.Notifications);
        Assert.True(service.Dismiss(added!.Id!));
        Assert.Empty(service.Notifications);
        Assert.Equal(2, changeCount);
    }

    [Fact]
    public void NotificationServiceDismissReturnsFalseForUnknownIdWithoutPublishing()
    {
        var service = new NotificationService();
        var changeCount = 0;
        service.NotificationsChanged += _ => changeCount++;

        Assert.False(service.Dismiss("unknown"));
        Assert.Equal(0, changeCount);
    }

    [Fact]
    public void SingleInstanceGuardAllowsOnlyOneOwnerAndCanBeReacquiredAfterDisposal()
    {
        var mutexName = $"Orbit.Tests.{Guid.NewGuid():N}";
        using var primary = new SingleInstanceGuard(mutexName);
        Assert.True(primary.IsPrimaryInstance);

        var secondaryIsPrimary = true;
        var secondaryThread = new Thread(() =>
        {
            using var secondary = new SingleInstanceGuard(mutexName);
            secondaryIsPrimary = secondary.IsPrimaryInstance;
        });
        secondaryThread.Start();
        Assert.True(secondaryThread.Join(TimeSpan.FromSeconds(5)));
        Assert.False(secondaryIsPrimary);

        primary.Dispose();
        using var replacement = new SingleInstanceGuard(mutexName);
        Assert.True(replacement.IsPrimaryInstance);
    }

    [Fact]
    public void SingleInstanceGuardRecoversAnAbandonedMutex()
    {
        var mutexName = $"Orbit.Tests.Abandoned.{Guid.NewGuid():N}";
        var ownerThread = new Thread(() =>
        {
            using var mutex = new Mutex(initiallyOwned: false, mutexName);
            mutex.WaitOne();
        });

        ownerThread.Start();
        Assert.True(ownerThread.Join(TimeSpan.FromSeconds(5)));

        using var recovered = new SingleInstanceGuard(mutexName);
        Assert.True(recovered.IsPrimaryInstance);
    }
}
