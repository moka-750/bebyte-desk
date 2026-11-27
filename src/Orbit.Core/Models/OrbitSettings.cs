namespace Orbit.Core.Models;

public enum OrbitTheme
{
    Dark,
    Light
}

public enum IslandPosition
{
    TopCenter,
    TopLeft,
    TopRight
}

public enum DockPosition
{
    Bottom,
    Left,
    Right
}

public sealed record PinnedApplication(string Name, string ExecutablePath);

public sealed class OrbitSettings
{
    public int SettingsSchemaVersion { get; set; } = 1;
    public bool StartWithWindows { get; set; }
    public bool EnableIsland { get; set; } = true;
    public bool EnableControlCenter { get; set; } = true;
    public bool EnableNotifications { get; set; } = true;
    public bool EnableDock { get; set; } = true;
    public bool EnableWidgets { get; set; } = true;
    public bool EnableAnimations { get; set; } = true;
    public double IslandScale { get; set; } = 1.0;
    public OrbitTheme Theme { get; set; } = OrbitTheme.Dark;
    public IslandPosition IslandPosition { get; set; } = IslandPosition.TopCenter;
    public DockPosition DockPosition { get; set; } = DockPosition.Bottom;
    public bool DockAutoHide { get; set; } = true;
    public string? DockMonitorDeviceName { get; set; }
    public string? WidgetMonitorDeviceName { get; set; }
    public string CenterActivationShortcut { get; set; } = "Alt+C";
    public List<PinnedApplication> PinnedApplications { get; set; } = new();

    public void Validate()
    {
        if (SettingsSchemaVersion is < 1 or > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(SettingsSchemaVersion), "The settings schema version is not supported.");
        }

        if (!Enum.IsDefined(Theme))
        {
            throw new ArgumentOutOfRangeException(nameof(Theme), "The selected theme is not supported.");
        }

        if (!Enum.IsDefined(IslandPosition))
        {
            throw new ArgumentOutOfRangeException(nameof(IslandPosition), "The selected island position is not supported.");
        }

        if (!double.IsFinite(IslandScale) || IslandScale is < 0.75 or > 1.5)
        {
            throw new ArgumentOutOfRangeException(nameof(IslandScale), "Island scale must be between 0.75 and 1.5.");
        }

        if (!Enum.IsDefined(DockPosition))
        {
            throw new ArgumentOutOfRangeException(nameof(DockPosition), "The selected dock position is not supported.");
        }

        if (DockMonitorDeviceName is not null && string.IsNullOrWhiteSpace(DockMonitorDeviceName))
        {
            throw new ArgumentException("Dock monitor device name cannot be empty.", nameof(DockMonitorDeviceName));
        }

        if (WidgetMonitorDeviceName is not null && string.IsNullOrWhiteSpace(WidgetMonitorDeviceName))
        {
            throw new ArgumentException("Widget monitor device name cannot be empty.", nameof(WidgetMonitorDeviceName));
        }

        if (string.IsNullOrWhiteSpace(CenterActivationShortcut))
        {
            throw new ArgumentException("A Control Center activation shortcut is required.", nameof(CenterActivationShortcut));
        }

        PinnedApplications ??= new List<PinnedApplication>();
        if (PinnedApplications.Any(application => application is null
            || string.IsNullOrWhiteSpace(application.Name)
            || string.IsNullOrWhiteSpace(application.ExecutablePath)))
        {
            throw new ArgumentException("Pinned applications must have a name and executable path.", nameof(PinnedApplications));
        }
    }
}
