# Orbit Desktop — Complete Technical Handover Report

Inspection date: 2026-11-27
Repository: `moka-750/bebyte-desk`
Report scope: repository source, configuration, tests, documentation, build state,
and Git state observed in the Codespaces workspace.

## 1. Project Overview

Orbit Desktop is intended to be an offline-first, lightweight Windows 10/11
desktop enhancement layer inspired by selected iOS/macOS interface concepts.
It is designed to coexist with Windows Explorer and must not replace or modify
Windows shell files or shell settings.

Planned product areas are Orbit Core, Dynamic Island, Orbit Control Center,
Notifications, Dock, Widgets, Settings/Themes, startup integration, and
eventual release packaging. The application targets 4 GB RAM and older Intel
Core i3 systems as design constraints, but no performance measurements exist.

### Technologies

- Language: C#
- Runtime: .NET 10, SDK observed as `10.0.403`
- Desktop UI: WPF
- App target: `net10.0-windows`
- Core target: `net10.0`
- Test framework: xUnit 2.9.3
- Test SDK: Microsoft.NET.Test.Sdk 17.14.1
- Native framework support: Windows Forms is used for the notification-area
  tray icon.
- Dependencies: no third-party runtime/package dependencies in App or Core.
- Persistence: local JSON in
  `%LOCALAPPDATA%/Orbit Desktop/settings.json`
- No Electron, Chromium, web wrapper, SQLite, cloud service, paid API, or
  external framework is used.

### Architecture

The repository is divided into platform-neutral Core state and Windows-specific
WPF/App integration:

- `src/Orbit.Core`: settings models, immutable status model, notification
  model, settings persistence, Island state, and notification history.
- `src/Orbit.App`: WPF windows, view models, Win32/COM/DXVA2 integration,
  tray icon, startup registration, and application lifecycle.
- `tests/Orbit.Core.Tests`: Core unit tests.

The solution `Orbit.Desktop.slnx` contains:

- `src/Orbit.App/Orbit.App.csproj`
- `src/Orbit.Core/Orbit.Core.csproj`
- `tests/Orbit.Core.Tests/Orbit.Core.Tests.csproj`

Relevant project configuration:

- `src/Orbit.App/Orbit.App.csproj`: WinExe, WPF and Windows Forms enabled,
  project reference to Orbit.Core.
- `src/Orbit.Core/Orbit.Core.csproj`: platform-neutral library.
- `tests/Orbit.Core.Tests/Orbit.Core.Tests.csproj`: xUnit test project.
- `.gitignore`: excludes `bin/`, `obj/`, `.vs/`, and Visual Studio user files.

## 2. Completed Work

The following descriptions distinguish source implementation from actual
Windows runtime verification. No Windows feature is marked working merely
because it cross-compiles.

### Phase 1 — Architecture and Orbit Core

Status: implemented at source/unit-test level; Windows behavior unverified.

Implemented:

- Typed settings models in
  [OrbitSettings.cs](/workspaces/bebyte-desk/src/Orbit.Core/Models/OrbitSettings.cs).
- Immutable status snapshot in
  [OrbitStatus.cs](/workspaces/bebyte-desk/src/Orbit.Core/Models/OrbitStatus.cs).
- Notification model and categories in
  [OrbitNotification.cs](/workspaces/bebyte-desk/src/Orbit.Core/Models/OrbitNotification.cs).
- Thread-safe Island state and status-change events in
  [IslandService.cs](/workspaces/bebyte-desk/src/Orbit.Core/Services/IslandService.cs).
- Validated settings copy/update/event behavior in
  [SettingsService.cs](/workspaces/bebyte-desk/src/Orbit.Core/Services/SettingsService.cs).
- Atomic JSON persistence in
  [JsonSettingsStore.cs](/workspaces/bebyte-desk/src/Orbit.Core/Services/JsonSettingsStore.cs)
  using a temporary sibling file and `File.Move(..., overwrite: true)`.
- Independent enablement fields for Island, Control Center, Notifications,
  Dock, and Widgets.

What works in practice:

- Core settings validation and persistence behavior is exercised by xUnit tests
  in [SettingsServiceTests.cs](/workspaces/bebyte-desk/tests/Orbit.Core.Tests/SettingsServiceTests.cs).
- Island status transitions and notification/battery state behavior are exercised
  by [IslandServiceTests.cs](/workspaces/bebyte-desk/tests/Orbit.Core.Tests/IslandServiceTests.cs).

Partial/missing:

- No settings migration framework; schema version 1 is only range-checked.
- No repository diagnostics or service container abstraction.
- No release schema migration policy or app-data reset policy.

### Phase 2 — Dynamic Island

Status: source implemented; not run or visually verified on Windows.

Implemented:

- WPF window in
  [MainWindow.xaml](/workspaces/bebyte-desk/src/Orbit.App/MainWindow.xaml)
  and [MainWindow.xaml.cs](/workspaces/bebyte-desk/src/Orbit.App/MainWindow.xaml.cs).
- MVVM state in
  [IslandViewModel.cs](/workspaces/bebyte-desk/src/Orbit.App/Views/IslandViewModel.cs).
- Collapsed/expanded state and easing animation.
- Top-center, top-left, and top-right placement.
- Island scale and dark/light theme rendering.
- Minute-aligned `DispatcherTimer` for local time.
- `Microsoft.Win32.SystemEvents.TimeChanged` handling.
- Battery and power text from `OrbitStatus`.
- Notification preview card.

What works in practice:

- Core expansion, state, and battery behavior has passing unit coverage.
- Cross-compilation confirms that XAML and C# compile, not runtime behavior.

Partial/missing:

- Native Acrylic/Mica is not implemented; the surface is translucent WPF with
  a brush and drop shadow.
- No Windows runtime visual or position validation.
- No actual notification producer workflow beyond calling
  `IslandService.ShowNotification`.
- No per-monitor DPI-specific placement validation.

### Phase 3 — Initial Windows System Integration

Status: source implemented; not run on Windows.

Implemented:

- Event-driven power status via `GetSystemPowerStatus`,
  `WM_POWERBROADCAST/PBT_APM_POWER_STATUS_CHANGE`, and resume messages in
  [WindowsPowerMonitor.cs](/workspaces/bebyte-desk/src/Orbit.App/Integrations/WindowsPowerMonitor.cs).
- Per-user startup registry management in
  [WindowsStartupManager.cs](/workspaces/bebyte-desk/src/Orbit.App/Integrations/WindowsStartupManager.cs).
- Window style and display-change behavior in
  [OrbitWindowBehavior.cs](/workspaces/bebyte-desk/src/Orbit.App/Integrations/OrbitWindowBehavior.cs).
- Notification-area tray icon and menu in
  [OrbitTrayIcon.cs](/workspaces/bebyte-desk/src/Orbit.App/Integrations/OrbitTrayIcon.cs).
- Closing the Island hides it rather than shutting the process.
- Lifecycle cleanup for power, tray, window, and component subscriptions.

What works in practice:

- Source cross-compiles.
- P/Invoke signatures and Win32 behavior have not been executed.

Partial/missing:

- No single-instance protection.
- No installer or startup rollback policy.
- Startup command behavior for `dotnet run` and published executables differs
  and has not been verified.
- No full tray state synchronization for component toggles.

### Phase 4 — Initial Orbit Control Center

Status: source implemented; Windows hardware/API validation pending.

Implemented:

- WPF Control Center in
  [ControlCenterWindow.xaml](/workspaces/bebyte-desk/src/Orbit.App/ControlCenterWindow.xaml)
  and [ControlCenterWindow.xaml.cs](/workspaces/bebyte-desk/src/Orbit.App/ControlCenterWindow.xaml.cs).
- Binding and command logic in
  [ControlCenterViewModel.cs](/workspaces/bebyte-desk/src/Orbit.App/Views/ControlCenterViewModel.cs).
- Master output volume through Core Audio in
  [WindowsAudioService.cs](/workspaces/bebyte-desk/src/Orbit.App/Integrations/WindowsAudioService.cs).
- DDC/CI brightness in
  [WindowsBrightnessService.cs](/workspaces/bebyte-desk/src/Orbit.App/Integrations/WindowsBrightnessService.cs).
- Battery/power status display.
- Wi-Fi, Bluetooth, display, and sound buttons that launch `ms-settings:` URIs.
- Component toggles, theme, Island position/scale, startup, and animation settings.

What works in practice:

- Cross-compiles.
- XAML is compiled into the app but has not been visually run.

Partial/missing:

- Core Audio behavior, callback delivery, COM cleanup, default-device switching,
  and actual volume changes are unverified.
- DDC/CI behavior is unverified; only the first compatible physical monitor is
  selected.
- Wi-Fi/Bluetooth actions only open Settings; they do not read or toggle radios.
- Control Center itself hardcodes its dark surface rather than fully applying
  the selected theme.
- Expand/collapse behavior is partial; it is scrollable and closable but does
  not implement a dedicated expanded/collapsed quick-settings state.

### Phase 5 — Orbit Center / Control Center

This overlaps with the existing implementation listed in the repository as
Phase/Stage 4.

Status: partial.

- Implemented: quick-settings layout, volume/brightness controls, battery
  information, theme/position settings, component toggles, native Settings
  launch actions, and a close action.
- Missing: direct Wi-Fi/Bluetooth status/toggles, full theme adaptation,
  dedicated expand/collapse semantics, accessibility polish, and verified
  activation.
- Configurable activation is implemented only as a global hot key in source,
  described below.

### Phase 6 — Orbit Dock

Status: partial source implementation; not Windows-tested.

Implemented:

- WPF Dock window in
  [DockWindow.xaml](/workspaces/bebyte-desk/src/Orbit.App/DockWindow.xaml)
  and [DockWindow.xaml.cs](/workspaces/bebyte-desk/src/Orbit.App/DockWindow.xaml.cs).
- Bottom, left, and right position settings.
- Enable/disable setting.
- Configurable auto-hide property.
- Pinned application model and settings persistence.
- Safe `Process.Start` launch attempts for pinned paths.
- Work-area-based placement and display-settings refresh.
- Tray toggle action.

What works in practice:

- Cross-compiles.
- Pinned app data can be persisted and read in Core tests.

Partial/missing:

- No pinned-app add/remove UI or shortcut chooser.
- No running application indicators.
- No hover animation or restrained visual transitions.
- Auto-hide is not operational: it has a property and `MouseEnter` show logic,
  but no hide/edge timer or mouse-leave behavior.
- Left/right Dock items remain horizontally oriented despite the window rotating
  to a vertical location.
- No true multi-monitor target selection; only `SystemParameters.WorkArea` is
  used.
- No taskbar interaction/overlap protection or edge-inset tuning.
- No icon extraction or application shortcut metadata.

### Phase 7 — Orbit Notifications

Status: partial.

Implemented:

- Central bounded notification service in
  [NotificationService.cs](/workspaces/bebyte-desk/src/Orbit.Core/Services/NotificationService.cs).
- Categories, timestamps, IDs, newest-first storage, 100-item limit, clear,
  and dismiss operations.
- Notification list WPF window in
  [NotificationWindow.xaml](/workspaces/bebyte-desk/src/Orbit.App/NotificationWindow.xaml)
  and [NotificationWindow.xaml.cs](/workspaces/bebyte-desk/src/Orbit.App/NotificationWindow.xaml.cs).
- Tray open-notifications action.
- Orbit preview publication: `App.Island_StatusChanged` receives
  `IslandService.StatusChanged` and calls `NotificationService.Add`.
- Native notification-area balloon bridge in `OrbitTrayIcon`.

What works in practice:

- Notification service add/dismiss/clear behavior passes unit tests.
- Cross-compilation only; no tray balloon or window behavior has been run.

Partial/missing:

- Notifications are not persisted; the central list is memory-only.
- Notification window only exposes a global Clear button; per-item dismiss is
  not wired into UI.
- No close button or drag behavior for the notifications window.
- No public in-app producer UI or external application producer integration.
- Incoming third-party Windows notifications are intentionally blocked.
- `App.Island_StatusChanged` adds previews even if
  `EnableNotifications` is false; the setting is checked only by the tray
  balloon and Island preview rendering.
- Duplicate-risk logic compares only object identity and does not persistently
  deduplicate notifications across previews.

### Phase 8 — Orbit Widgets

Status: partial source implementation; not Windows-tested.

Implemented:

- WPF widget window in
  [WidgetWindow.xaml](/workspaces/bebyte-desk/src/Orbit.App/WidgetWindow.xaml)
  and [WidgetWindow.xaml.cs](/workspaces/bebyte-desk/src/Orbit.App/WidgetWindow.xaml.cs).
- Enable/disable setting.
- Local time refresh with a one-minute `DispatcherTimer`.
- Event-driven battery/power refresh through `IslandService.StatusChanged`.

Partial/missing:

- It is only a single local-time/power card, not a widget system.
- Position is fixed near the lower/right work area using `Top = workArea.Top + 620`,
  which is not robust for small or short displays.
- There is no widget configuration UI or multiple-widget framework.
- Widget timer runs even when widgets are disabled.
- No Windows/runtime visual validation or performance measurement.

### Phase 9 — Settings and Themes

Status: partial.

Implemented:

- Settings schema v1 and validation.
- JSON persistence and settings copy behavior.
- Dark/light Island theme.
- Island position and scale.
- Independent component enablement.
- Dock position/auto-hide setting.
- Pinned application list model.
- Control Center shortcut text setting.
- `Alt+C`-style global hot-key source implementation in `App.Register...`.

Partial/missing:

- No settings migration or backup/reset UI.
- No theme system shared across every window; Dock, Notifications, Widgets,
  and part of Control Center use fixed styles.
- No keyboard shortcut capture UI or shortcut conflict selection UX.
- Shortcut parser accepts only modifier-plus-letter and silently ignores unknown
  modifier names in some inputs.
- No accessibility/high-contrast design pass.
- No pinned-app management UI.
- No settings diagnostics or export/import.

### Phase 10 — Installer and Release Readiness

Status: not implemented / blocked.

Missing:

- MSI/MSIX installer or uninstaller.
- Per-user startup cleanup policy on uninstall.
- App-data retention/removal policy.
- Code signing.
- Upgrade/migration strategy.
- Single-instance protection.
- Updater.
- Windows CI.
- Packaging metadata.
- Performance baseline and target-hardware validation.
- Security review and release/license checks.

## 3. Technical Architecture

### Application entry point

- WPF application entry is
  [App.xaml](/workspaces/bebyte-desk/src/Orbit.App/App.xaml) and
  [App.xaml.cs](/workspaces/bebyte-desk/src/Orbit.App/App.xaml.cs).
- `App.OnStartup` loads `SettingsService`, creates `IslandService` and
  `NotificationService`, constructs the Island, Dock, and Widget windows,
  attaches power monitoring and window behavior, creates the tray icon, applies
  startup preference, and registers the Control Center hot key.
- `ShutdownMode` is `OnExplicitShutdown`, so the process exits through
  `ExitOrbit` or application exit cleanup rather than automatically following
  one window.
- `App.OnExit` and `ExitOrbit` call `Cleanup`.

### Core services

- `SettingsService`: copy/validate/update/persist settings and publish
  `SettingsChanged`.
- `JsonSettingsStore`: load/save a local JSON settings file.
- `IslandService`: lock-protected Island status snapshot and
  `StatusChanged` events.
- `NotificationService`: lock-protected in-memory central notification list,
  bounded to 100 by default.

### Core communication

Components communicate primarily through events and shared service instances:

- `SettingsService.SettingsChanged` notifies App, Island, Control Center,
  window behavior, Dock, Widget, and tray icon subscribers.
- `IslandService.StatusChanged` updates Island, Control Center, Widget,
  power-driven notification history, and tray notification balloons.
- `NotificationService.NotificationsChanged` updates the notification window.
- WPF view models implement `INotifyPropertyChanged`.
- Cross-thread updates are marshaled with `Dispatcher.BeginInvoke` or
  `Dispatcher.CheckAccess`.

### Windows integrations

- Battery: Kernel32 `GetSystemPowerStatus` plus WndProc power messages.
- Startup: `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\OrbitDesktop`.
- Window: Win32 extended styles `WS_EX_TOOLWINDOW` and `WS_EX_NOACTIVATE`.
- Display changes: `SystemEvents.DisplaySettingsChanged`.
- System clock: `SystemEvents.TimeChanged`.
- Audio: Core Audio COM interfaces for default render endpoint volume.
- Brightness: DXVA2 physical-monitor APIs and DDC/CI.
- Settings launch: `Process.Start` with `ms-settings:` shell URIs.
- Application launch: `Process.Start` with `UseShellExecute=true`.
- Tray: Windows Forms `NotifyIcon`.
- Hot key: Win32 `RegisterHotKey` and `UnregisterHotKey`.

### Settings and persistence

- Default file location: `%LOCALAPPDATA%/Orbit Desktop/settings.json`.
- JSON enum values are string-converted.
- `OrbitSettings.Validate` validates theme, Island position, Dock position,
  scale, schema version, shortcut, and pinned application fields.
- Settings updates are copy-on-update and saved before replacing `_current`.
- Save uses a GUID temporary sibling file and atomic overwrite move.
- Notification history and window state are not persisted.
- Pinned applications are persisted as name/path records.

### Event handling and background activity

- Island: one minute-aligned UI timer plus time-change event.
- Widget: one separate minute UI timer plus status-change event.
- Power: WndProc event handling with no polling.
- Audio: COM callback from selected default output endpoint.
- Dock: display-change event; no continuous timer.
- Tray: native menu and Island status-change event.
- Hot key: native window message hook.
- Brightness and startup operations occur on user/change actions.

### Error handling

- Settings load failures show a fatal message and shut down.
- Settings save failures are reported by `ControlCenterViewModel.SettingsStatus`.
- Startup, power, launch, COM, brightness, tray, and cleanup failures generally
  produce warnings or UI status strings.
- Settings startup catch does not comprehensively handle all possible
  deserialization and I/O exceptions.
- COM callback and P/Invoke cleanup errors are aggregated in some paths.
- Broad exception handling is not consistently used, but some specific
  exceptions are reported.

### Application lifecycle

- Explicit shutdown.
- Island close is intercepted and hidden.
- Control Center closes and disposes audio/brightness controls.
- Notification, Dock, and Widget windows unsubscribe from events on close.
- Tray icon is disposed on cleanup.
- Power and window behavior hooks are unsubscribed/disposed.
- Hot-key source and registration are removed during cleanup.
- Dock and Widget are closed during app cleanup.
- No `Dispose` implementation for `NotificationService` or `IslandService`
  is required because they contain no unmanaged resources.

## 4. Current Features

| Feature | Status | Relevant files | Dependencies | Still needed |
|---|---|---|---|---|
| Orbit Core models/services | Partial | `Orbit.Core/Models/*.cs`, `Orbit.Core/Services/*.cs` | .NET 10 | Migration framework, diagnostics, more API tests |
| Dynamic Island | Partial | `MainWindow.xaml/.cs`, `IslandViewModel.cs`, `IslandService.cs`, `OrbitWindowBehavior.cs` | WPF, Win32, power monitor | Windows UI/runtime validation, real notifications |
| Control Center UI | Partial | `ControlCenterWindow.xaml/.cs`, `ControlCenterViewModel.cs` | WPF | Full theme adaptation, dedicated expand/collapse, accessibility |
| Wi-Fi/Bluetooth status | Missing | `ControlCenterWindow.xaml/.cs` | Windows Settings URI | Direct supported APIs or accurate unavailable state |
| Wi-Fi/Bluetooth toggles | Missing | No implementation | Windows APIs/permissions | Implement only if supported; otherwise keep Settings links |
| Volume control | Partial | `WindowsAudioService.cs`, Control Center | Windows Core Audio/COM | Windows callback/runtime/endpoint-switch testing |
| Brightness control | Partial | `WindowsBrightnessService.cs`, Control Center | DXVA2/DDC-CI | Multi-monitor support and Windows hardware testing |
| Battery/power information | Partial | `WindowsPowerMonitor.cs`, Core status | Kernel32, power WndProc | Windows 10/11 and battery/no-battery testing |
| Dark/light theme | Partial | `OrbitSettings.cs`, `MainWindow.xaml.cs`, Control Center XAML | WPF | Shared theme resources across all windows |
| Dock | Partial | `DockWindow.xaml/.cs`, dock settings | WPF, Win32 work area | Pin UI, running indicators, real auto-hide, vertical layout, monitor handling |
| Pinned app launch | Partial | `PinnedApplication`, `DockWindow.xaml/.cs` | Windows shell | Add/remove/validate UI and icon handling |
| Running app indicators | Missing | No implementation | Win32 process/window APIs | Define allowed app-to-process mapping and event behavior |
| Notifications list | Partial | `NotificationService.cs`, `NotificationWindow.*` | WPF, Core | Persistence, per-item dismiss, real producer, UI controls |
| Notification balloons | Partial | `OrbitTrayIcon.cs` | Windows Forms NotifyIcon | Windows runtime and notification-settings testing |
| Third-party notifications | Blocked | No implementation | Packaged/MSIX identity and consent | Packaging and permission architecture decision |
| Widgets | Partial | `WidgetWindow.xaml/.cs` | WPF, IslandService | Widget framework, configuration, monitor-safe placement |
| Settings persistence | Partial | `JsonSettingsStore.cs`, `SettingsService.cs` | Local JSON | Migration, reset/export/import, diagnostics |
| Configurable shortcut | Partial | `App.xaml.cs`, Control Center XAML | RegisterHotKey | Capture UI, stricter validation, conflicts, tests |
| Startup with Windows | Partial | `WindowsStartupManager.cs`, App | HKCU Run registry | Windows runtime testing and uninstall cleanup |
| Tray menu | Partial | `OrbitTrayIcon.cs` | Windows Forms | Runtime/menu state testing |
| Installer/package | Missing | No packaging project | MSI/MSIX/tooling | Installer, signing, upgrade/uninstall policy |
| Single-instance behavior | Missing | No implementation | Named mutex/event | Add before MVP release |
| CI | Missing | No workflow | GitHub Actions | Windows build/test workflow |

## 5. Build and Test Status

### Environment

- OS: Ubuntu 24.04 in Codespaces
- SDK: .NET SDK `10.0.403`
- The repository has not been launched or tested on Windows in this session.

### Exact build commands

Final verification command:

```sh
dotnet build Orbit.Desktop.slnx -p:EnableWindowsTargeting=true
```

Result:

```text
Build succeeded.
0 Warning(s)
0 Error(s)
Orbit.Core, Orbit.Core.Tests, and Orbit.App compiled successfully.
Orbit.App compiled for net10.0-windows.
```

The final test command:

```sh
dotnet test Orbit.Desktop.slnx -p:EnableWindowsTargeting=true --no-build
```

Result:

```text
Passed: 9
Failed: 0
Skipped: 0
Duration: 209 ms
```

The equivalent test command previously documented in the repository is:

```sh
dotnet test Orbit.Desktop.slnx -p:EnableWindowsTargeting=true
```

The final no-build test invocation uses the assemblies produced by the final
build. This project is Core-only for unit testing.

### Build diagnostic history

During implementation, intermediate builds encountered source errors that were
resolved before final verification:

- Ambiguous `MessageBox` references in `DockWindow.xaml.cs` between
  `System.Windows.Forms.MessageBox` and `System.Windows.MessageBox`.
- A misplaced/public test method error in `SettingsServiceTests.cs`.
- Missing `NotificationCategory` namespace imports in notification tests.
- Duplicate using warnings in `SettingsServiceTests.cs`.

The final cross-build had 0 warnings and 0 errors.

### Automated tests

`IslandServiceTests.cs`:

1. `ShowNotificationPublishesPreviewAndExpandsIsland`
2. `BatteryUpdatesRejectOutOfRangeValues`
3. `BatteryUpdateIncludesChargingAndAcPowerState`
4. `ClearingNotificationDoesNotChangeExpandedState`
5. `NotificationServiceMaintainsNewestFirstAndSupportsDismissAndClear`

`SettingsServiceTests.cs`:

1. `JsonSettingsStoreRoundTripsSettings`
2. `SettingsServicePersistsOnlyValidatedUpdates`
3. `ComponentSettingsCanBeDisabledIndependently`
4. `DockAndWidgetSettingsRoundTripIndependently`

These tests cover only Core models/services. They do not start WPF, call COM,
execute P/Invoke, modify the Windows registry, or launch a real notification.

### Features actually run

In this environment:

- Core unit tests were executed.
- Core build and Windows-targeted cross-build were executed.
- No WPF windows were opened.
- No Windows APIs were invoked.
- No settings file at the real Windows location was used.
- No battery, AC, audio, brightness, registry, tray, hot-key, Dock, Widget,
  notification-window, or display behavior was executed.

### Cannot be tested in Linux Codespaces

- WPF rendering and window lifecycle.
- Win32 window styles, topmost behavior, and non-activation.
- Work area, monitor, DPI, resolution, and multi-monitor behavior.
- Core Audio COM and callback behavior.
- DXVA2/DDC-CI monitor support.
- `GetSystemPowerStatus` and power broadcast behavior.
- Windows Forms tray icon and balloon behavior.
- `ms-settings:` URI behavior.
- Global hot-key registration/conflicts.
- Registry startup behavior.
- Notification permissions/settings behavior.
- Shutdown cleanup of real COM/monitor/tray resources.
- RAM/CPU and low-end hardware performance.

### Requires Windows 10 or 11 validation

- Launch and interact with every window.
- Verify Island themes, positions, scaling, animation, and close/hide behavior.
- Verify battery, charging, AC, resume, and no-battery states.
- Verify startup registration and removal.
- Verify display-change and non-activation behavior.
- Verify volume callbacks and default endpoint switches.
- Verify supported/unsupported brightness hardware.
- Verify Settings links.
- Verify hot-key conflict and cleanup behavior.
- Verify Dock position, auto-hide, and taskbar overlap.
- Verify notification balloons and central notification window.
- Verify widget placement on small and multi-monitor configurations.
- Measure CPU/RAM and startup behavior.

## 6. Bugs and Technical Debt

### Confirmed source issues

1. Dock auto-hide is incomplete.
   - `DockAutoHide` is persisted and read.
   - There is no hide-on-mouse-leave, edge reveal/hide timer, or hidden state.
   - `MouseEnter` only calls `Show`.

2. Dock orientation/position implementation is incomplete.
   - `ItemsPanelTemplate` remains horizontal for left/right.
   - Window height/width and work-area placement are basic, not multi-monitor
     aware.

3. No pinned-app management UI.
   - `PinnedApplications` can only be set through settings or code/tests.
   - No add/remove/edit flow exists.

4. Notification dismiss is not exposed in UI.
   - `NotificationService.Dismiss(id)` exists.
   - The WPF list has no per-item dismiss button or handler.

5. Notification publication may ignore the enabled state.
   - `App.Island_StatusChanged` calls `NotificationService.Add` whenever a
     preview changes.
   - It does not check `_settings.Current.EnableNotifications`.
   - The tray and Island separately check enablement.

6. Notifications are memory-only.
   - No persistent notification history.
   - History is lost on process exit.

7. Notification window lacks a close button and dragging behavior.
   - It can only close via window close mechanisms or app shutdown.

8. Widget timer and placement issues.
   - The timer continues even if widgets are disabled.
   - `Top = workArea.Top + 620` can be below a short work area.
   - No monitor selection or DPI-aware positioning.

9. Shortcut parsing is too permissive/incomplete.
   - Unknown modifier names are converted to zero.
   - Only letter final keys are supported.
   - No validation in `OrbitSettings.Validate` for actual parse format.

10. Hot-key registration errors can leave UI/hook state stale.
    - Conflict registration failure is displayed, but `_appliedHotKey` is set
      anyway.
    - Hook remains attached even if `RegisterHotKey` fails.

11. Theme implementation is inconsistent.
    - Island applies dark/light.
    - Control Center surface is largely fixed dark.
    - Dock, Notification, and Widget windows use fixed colors.

12. Brightness implementation controls only the first DDC/CI monitor.
    - It does not support per-monitor selection.
    - Laptop panels that lack DDC/CI remain unsupported by design.

13. Audio endpoint is bound once.
    - Switching the default endpoint while Control Center is open is not
      detected or rebound.

14. Startup update error state is incomplete.
    - The settings save can succeed before startup registry application fails.
    - `_appliedStartupPreference` stays unchanged and displays an error, but the
      settings checkbox still reflects the persisted value.

15. Startup load catches are incomplete.
    - `InvalidDataException` is not explicitly caught in `App.OnStartup`.
    - Other deserialization/I/O exceptions may escape startup handling.

16. Settings save catches are incomplete.
    - `ControlCenterViewModel.UpdateSettings` catches selected I/O/JSON/argument
      exceptions but not every possible `InvalidOperationException` or security
      error that a save could produce.

17. No settings migration.
    - JSON from schema 0 or a future schema fails validation rather than being
      migrated or backed up.

18. No single-instance protection.
    - Multiple processes can create duplicate tray icons and register the same
      hot key.

19. No installer or signing.
    - Startup executable path differs for development and installed contexts.

20. Accessibility is incomplete.
    - No explicit keyboard navigation audit.
    - No high-contrast theme.
    - Some controls have no clear automation names/labels.

### Potential lifecycle/architecture issues

- `App.Cleanup` closes windows and disposes the tray/power/window/hot-key
  resources, but cleanup across window-specific subscriptions should be tested
  under Windows.
- `ControlCenterViewModel.Dispose` throws aggregate cleanup errors instead of
  reporting and continuing uniformly.
- `WindowsAudioService.Dispose` unregisters, releases COM objects, then calls
  `Check(result)` after cleanup; COM/object cleanup and callback behavior need
  Windows verification.
- `OrbitTrayIcon` has `_lastNotification` in addition to App `_lastOrbitNotification`,
  with separate deduplication state.
- `NotificationService` invokes events outside the lock, which is generally safe
  but subscriber exceptions can propagate out of `Add`, `Dismiss`, or `Clear`.
- There is no central producer interface for notifications; direct
  `IslandService.ShowNotification` is the only supported Core entry.

### Security concerns

- Pinned application paths are launched with `UseShellExecute=true` without
  application identity or signature validation.
- The settings file may contain arbitrary executable paths and is only validated
  as non-empty strings, not canonicalized or existence-checked.
- Startup registry code writes only to `HKCU` and quotes the executable path,
  but executable-location validation and installed/development command behavior
  should be hardened.
- Notification content is local and not cloud-transmitted.
- No secrets or API keys are present.
- No shell files are modified in source.
- No evidence of shell replacement or Explorer modification.

### Performance risks

- Four WPF surfaces can exist: Island, Control Center, Notification, Dock,
  and Widget.
- Island and Widget each have timers.
- WPF effects such as drop shadows and transparency can consume resources.
- Notification window recreates the entire observable item collection on every
  notification change.
- Dock, notification, and widget windows may remain allocated when disabled.
- No idle or active CPU/RAM measurements exist.

## 7. Remaining Work

### Must fix before MVP

- [ ] Prove that the app launches and shuts down cleanly on Windows.
- [ ] Fix Dock auto-hide or clearly remove the setting until implemented.
- [ ] Implement pinned-app add/remove UI and validate executable paths.
- [ ] Fix or remove incomplete running-indicator claims.
- [ ] Implement Notification window close/per-item dismiss behavior.
- [ ] Persist notifications or explicitly label history as session-only.
- [ ] Prevent notification publication when notifications are disabled.
- [ ] Add a real, documented Orbit notification producer workflow.
- [ ] Fix single-instance behavior or document it as unsupported.
- [ ] Make startup enable/disable and failure handling consistent.
- [ ] Complete settings exception handling and corrupt-settings recovery.
- [ ] Apply themes consistently across all Orbit windows.
- [ ] Fix Widget monitor-safe placement.
- [ ] Add strict shortcut parsing and validation.
- [ ] Fix hot-key conflict registration state.
- [ ] Add a close/hide path for every top-level overlay.
- [ ] Add basic automated tests for settings, notifications, and state transitions.

### Must implement before Windows testing

- [ ] Add a Windows diagnostic/logging mode to surface native integration errors.
- [ ] Add a repeatable test producer for `IslandService.ShowNotification`.
- [ ] Provide a way to test startup registry enable/disable.
- [ ] Add test affordances for battery, AC, no-battery, volume, and brightness.
- [ ] Verify P/Invoke and COM declaration correctness.
- [ ] Add multi-monitor test selectors or diagnostics.
- [ ] Add pinned-app launch validation and icon metadata.
- [ ] Decide notification scope and package requirements.
- [ ] Ensure app can be run from a real `.exe`, not only `dotnet run`.

### Must fix before release

- [ ] Add an MSI/MSIX installer and uninstaller.
- [ ] Define app-data retention/removal policy.
- [ ] Implement startup registry cleanup on uninstall.
- [ ] Implement settings schema migration and backup.
- [ ] Add code signing.
- [ ] Add single-instance protection.
- [ ] Add Windows 10 and Windows 11 CI.
- [ ] Complete Windows 10/11 and target-hardware test matrix.
- [ ] Measure CPU/RAM and startup/idle cost.
- [ ] Complete accessibility and high-contrast validation.
- [ ] Complete security review of paths, startup, COM, P/Invoke, and notification
      integrations.
- [ ] Add license and third-party dependency/re-distribution review.
- [ ] Decide and implement updater policy, or explicitly omit it.
- [ ] Add release documentation and support boundary.

### Optional future improvements

- [ ] Packaged MSIX notification listener integration.
- [ ] Additional widget types.
- [ ] Per-monitor brightness selection.
- [ ] Audio mute/mute-state controls.
- [ ] Audio default-device change rebinding.
- [ ] Running application indicators and app switching.
- [ ] Dock drag/drop pinning and custom ordering.
- [ ] Native Acrylic/Mica where supported.
- [ ] Settings import/export.
- [ ] Localization.
- [ ] Extended diagnostic export.

## 8. Performance

Not measured.

Idle RAM: not measured.

Idle CPU: not measured.

Active RAM: not measured.

Active CPU: not measured.

Known background activity:

- Island minute-aligned `DispatcherTimer`.
- Island `SystemEvents.TimeChanged` subscription.
- Widget minute `DispatcherTimer`.
- Power WndProc event subscription.
- Audio COM callback when Control Center is open.
- DDC/CI monitor handles while Control Center is open.
- Windows Forms tray icon/menu.
- Global hot-key WndProc hook.
- Dock display-change subscription.

Known performance risks:

- Four additional WPF surfaces can increase process/graphics resource usage.
- Transparency, drop shadows, and animations may affect older systems.
- Widget timer runs when widgets are disabled.
- No startup, idle, and active measurement baseline exists.
- No 4 GB/older i3 validation exists.

## 9. Git and Repository Status

Observed branch and upstream:

- Branch: `main`
- Upstream: `origin/main`
- HEAD: `39e903f Initial commit`
- Latest commit visible in repository: `39e903f Initial commit`

Working tree:

- Modified: `README.md`
- Untracked:
  - `.gitignore`
  - `AGENTS.md`
  - `Orbit.Desktop.slnx`
  - `PROJECT_CONTEXT.md`
  - `src/`
  - `tests/`

Repository state:

- The repository is not clean.
- The implementation files are untracked relative to commit `39e903f`.
- No changes from this handover task should be committed.
- No commit, push, publish, or deployment was performed.
- Generated `bin/` and `obj/` directories exist locally but are excluded by
  `.gitignore`.

The Git status result was:

```text
## main...origin/main
 M README.md
?? .gitignore
?? AGENTS.md
?? Orbit.Desktop.slnx
?? PROJECT_CONTEXT.md
?? src/
?? tests/
```

`PROJECT_HANDOVER.md` is intended to be the only newly created handover artifact.

## 10. Exact Next Steps

The practical next sequence is:

1. Obtain and preserve the current repository state as a real Windows working
   branch or commit before source work, since almost all implementation is
   currently untracked.
2. Add single-instance protection before any second development window or
   hot-key/tray testing.
3. Add or use a real notification producer entry point.
   - Next relevant file: `IslandService.cs` or a new App producer service.
   - Dependencies: `SettingsService.EnableNotifications`,
     `NotificationService`, `OrbitTrayIcon`.
4. Complete Notification MVP behavior.
   - Fix enable-state publication in `App.xaml.cs`.
   - Add per-item dismiss and close behavior in `NotificationWindow.*`.
   - Decide and document whether history is session-only.
5. Complete or disable Dock auto-hide.
   - Primary file: `DockWindow.xaml.cs`.
   - Add `MouseLeave`, reveal/hide edge behavior, and monitor-safe placement.
   - Add pinned-app management UI before claiming pinning is complete.
6. Fix the shortcut model and registration.
   - Update `OrbitSettings.Validate`.
   - Improve `App.ParseShortcut` and conflict handling.
   - Add shortcut capture UI in `ControlCenterWindow.xaml`.
7. Fix startup failure consistency.
   - Add startup validation and cleanup policy in `App.xaml.cs` and
     `WindowsStartupManager.cs`.
   - Make startup settings UI reflect actual registry state.
8. Consolidate themes.
   - Create shared WPF resources for Island, Control Center, Dock,
     Notifications, and Widgets.
   - Replace fixed window surfaces.
9. Harden lifecycle and corrupt settings handling.
   - Catch `InvalidDataException` and relevant I/O/security exceptions.
   - Standardize window cleanup and native unsubscription.
10. Move to a real Windows machine or VM.
    - Build:

      ```sh
      dotnet build Orbit.Desktop.slnx
      dotnet test Orbit.Desktop.slnx
      ```

    - Launch:

      ```sh
      dotnet run --project src/Orbit.App/Orbit.App.csproj
      ```

    - Run the Windows verification matrix in `PROJECT_CONTEXT.md`.
11. Validate native integrations individually:
    - battery/AC/no battery,
    - startup registry,
    - Island window styles,
    - audio volume and endpoint switching,
    - DDC/CI brightness and unsupported monitors,
    - Settings URI launch,
    - tray and balloon,
    - hot-key registration/conflicts,
    - Dock/taskbar/multi-monitor behavior,
    - shutdown cleanup.
12. Measure performance before claiming 4 GB/older i3 suitability.
13. Add packaging, signing, migration, updater policy, CI, and release checks.
