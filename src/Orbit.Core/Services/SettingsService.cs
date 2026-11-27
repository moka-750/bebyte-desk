using Orbit.Core.Models;

namespace Orbit.Core.Services;

public sealed class SettingsService
{
    private readonly object _sync = new();
    private readonly ISettingsStore _store;
    private OrbitSettings _current;

    public SettingsService(ISettingsStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _current = _store.Load();
        _current.Validate();
    }

    public event Action<OrbitSettings>? SettingsChanged;

    public OrbitSettings Current
    {
        get
        {
            lock (_sync)
            {
                return Copy(_current);
            }
        }
    }

    public void Update(Action<OrbitSettings> change)
    {
        ArgumentNullException.ThrowIfNull(change);

        OrbitSettings updated;
        lock (_sync)
        {
            updated = Copy(_current);
            change(updated);
            updated.Validate();
            _store.Save(updated);
            _current = updated;
        }

        SettingsChanged?.Invoke(Copy(updated));
    }

    private static OrbitSettings Copy(OrbitSettings settings) => new()
    {
        StartWithWindows = settings.StartWithWindows,
        EnableIsland = settings.EnableIsland,
        EnableControlCenter = settings.EnableControlCenter,
        EnableNotifications = settings.EnableNotifications,
        EnableDock = settings.EnableDock,
        EnableWidgets = settings.EnableWidgets,
        EnableAnimations = settings.EnableAnimations,
        IslandScale = settings.IslandScale,
        Theme = settings.Theme,
        IslandPosition = settings.IslandPosition,
        SettingsSchemaVersion = settings.SettingsSchemaVersion,
        DockPosition = settings.DockPosition,
        DockAutoHide = settings.DockAutoHide,
        DockMonitorDeviceName = settings.DockMonitorDeviceName,
        WidgetMonitorDeviceName = settings.WidgetMonitorDeviceName,
        CenterActivationShortcut = settings.CenterActivationShortcut,
        PinnedApplications = settings.PinnedApplications
            .Select(application => new PinnedApplication(application.Name, application.ExecutablePath))
            .ToList()
    };
}
