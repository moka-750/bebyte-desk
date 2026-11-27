using Orbit.Core.Models;

namespace Orbit.Core.Services;

public sealed class IslandService
{
    private readonly object _sync = new();
    private OrbitStatus _status = new();

    public event Action<OrbitStatus>? StatusChanged;

    public OrbitStatus Status
    {
        get
        {
            lock (_sync)
            {
                return _status;
            }
        }
    }

    public void ToggleExpanded()
    {
        Update(status => status with { IsIslandExpanded = !status.IsIslandExpanded });
    }

    public void SetExpanded(bool isExpanded)
    {
        Update(status => status with { IsIslandExpanded = isExpanded });
    }

    public void UpdateTime(DateTimeOffset? currentTime = null)
    {
        Update(status => status with { CurrentTime = currentTime ?? DateTimeOffset.Now });
    }

    public void UpdateBattery(int? percentage, bool isCharging, bool? isOnAcPower = null)
    {
        if (percentage is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(percentage), "Battery percentage must be between 0 and 100.");
        }

        Update(status => status with
        {
            BatteryPercentage = percentage,
            IsCharging = percentage.HasValue && isCharging,
            IsOnAcPower = percentage.HasValue ? isOnAcPower : null
        });
    }

    public void ShowNotification(string title, string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(message);

        Update(status => status with
        {
            Notification = new OrbitNotification(title, message, DateTimeOffset.Now),
            IsIslandExpanded = true
        });
    }

    public void ClearNotification()
    {
        Update(status => status with { Notification = null });
    }

    private void Update(Func<OrbitStatus, OrbitStatus> update)
    {
        OrbitStatus updated;
        lock (_sync)
        {
            updated = update(_status);
            if (updated == _status)
            {
                return;
            }

            _status = updated;
        }

        StatusChanged?.Invoke(updated);
    }
}
