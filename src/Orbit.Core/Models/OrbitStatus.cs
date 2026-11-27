namespace Orbit.Core.Models;

public sealed record OrbitStatus
{
    public DateTimeOffset CurrentTime { get; init; } = DateTimeOffset.Now;
    public int? BatteryPercentage { get; init; }
    public bool IsCharging { get; init; }
    public bool? IsOnAcPower { get; init; }
    public OrbitNotification? Notification { get; init; }
    public bool IsIslandExpanded { get; init; }
}
