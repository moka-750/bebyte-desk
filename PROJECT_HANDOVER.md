# Orbit Desktop — Technical Handover

Inspection/update date: 2026-11-27
Repository: `moka-750/bebyte-desk`
Scope: existing project and MVP repairs implemented locally in this workspace. No
commit, push, publish, or deployment was performed.

## 1. Project Overview

Orbit Desktop is intended to be a lightweight, offline-first Windows 10/11
desktop enhancement that coexists with Windows Explorer. It must not replace
Windows Shell or modify critical Windows files. Planned surfaces include Orbit
Core, a Dynamic Island, Control Center, notifications, Dock, widgets, settings,
and release packaging.

### Technologies and structure

- C#, .NET 10 (`net10.0` Core and `net10.0-windows` WPF application).
- WPF for the desktop UI; Windows Forms is enabled for the notification-area
  tray icon and monitor enumeration.
- xUnit tests in `tests/Orbit.Core.Tests`.
- No third-party App/Core package dependencies; test dependencies are xUnit and
  Microsoft.NET.Test.Sdk.
- Local JSON settings at `%LOCALAPPDATA%/Orbit Desktop/settings.json`.
- No Electron, Chromium, cloud service, paid API, installer, or updater.

Solution: `Orbit.Desktop.slnx`, containing:

- `src/Orbit.App/Orbit.App.csproj`: WPF WinExe and Windows Forms integration.
- `src/Orbit.Core/Orbit.Core.csproj`: platform-neutral models/services.
- `tests/Orbit.Core.Tests/Orbit.Core.Tests.csproj`: automated Core tests.

Main App areas are `App.xaml(.cs)`, WPF windows and view models under
`src/Orbit.App`, plus Windows integrations under
`src/Orbit.App/Integrations`. Core models and services are under
`src/Orbit.Core/Models` and `src/Orbit.Core/Services`.

## 2. Development Phases 1–10

Status distinguishes source implementation and automated Core coverage from
runtime behavior. The WPF/Windows-specific parts have not been executed on
Windows in this session.

### Phase 1 — Architecture and Orbit Core

**Status: implemented at source/Core-test level.**

- `OrbitSettings`, `OrbitStatus`, `OrbitNotification`, and related enums define
  validated settings and state.
- `SettingsService` copies, validates, saves, and publishes changed settings.
- `JsonSettingsStore` reads/writes local JSON, using a temporary file and
  replacement for saving. It now supports explicit backup of an existing
  invalid settings file.
- `IslandService` holds status and publishes changes; `NotificationService`
  manages a bounded in-memory notification list.
- Tests cover state, settings, notification enablement/dismissal, persistence,
  and helpers. Current Core suite: 43 passing tests.

**Still missing:** schema migration, notification persistence, logging/diagnostic
facilities, and an App-wide service composition abstraction.

### Phase 2 — Dynamic Island

**Status: implemented in source; Windows UI/runtime unverified.**

- `MainWindow.xaml(.cs)` and `Views/IslandViewModel.cs` implement the Island
  surface, positioning, scaling, expand/collapse, preview card, and local time.
- Time refresh is minute-aligned and also handles Windows time-change events.
- Power data comes from shared `IslandService` state.

**Partial/missing:** no native Acrylic/Mica; no Windows visual/DPI verification;
notification previews are Orbit-generated rather than captured from other apps.

### Phase 3 — Initial Windows integration

**Status: implemented in source; Windows runtime unverified.**

- `Integrations/WindowsPowerMonitor.cs`: `GetSystemPowerStatus` and power
  broadcast handling.
- `Integrations/WindowsStartupManager.cs`: current-user Run registry key.
- `Integrations/OrbitWindowBehavior.cs`: window styles and display behavior.
- `Integrations/OrbitTrayIcon.cs`: notification-area menu and balloon support.
- `App.xaml.cs`: single-instance named mutex, lifecycle wiring, startup, hotkey,
  theme and service coordination.

**Partial/missing:** all Windows API behavior requires real Windows validation;
startup uninstall cleanup and release packaging are absent.

### Phase 4 — Initial Control Center

**Status: implemented in source; hardware and UI runtime unverified.**

- `ControlCenterWindow.xaml(.cs)` and `Views/ControlCenterViewModel.cs` provide
  settings and system control UI.
- `Integrations/WindowsAudioService.cs` uses Core Audio COM; brightness uses
  DXVA2/DDC-CI through `WindowsBrightnessService.cs`.
- Wi-Fi/Bluetooth buttons open native Settings pages; they do not directly
  query or switch radios.

**Partial/missing:** actual COM, DDC/CI, layout, and hardware behavior untested.
Brightness selects the first supported physical monitor.

### Phase 5 — Orbit Center / Control Center

**Status: partial.** Quick settings, volume/brightness controls, power
information, component settings, theme control, and hotkey activation exist in
source. Shared theme resources and configurable shortcut handling were improved
in this repair set. Direct Wi-Fi/Bluetooth radio status/toggle is not
implemented; Settings links are used. Dedicated expand/collapse behavior and
Windows runtime verification remain.

### Phase 6 — Orbit Dock

**Status: partial; basic MVP repair implemented in source.**

- `DockWindow.xaml(.cs)` supports bottom/left/right layout, selected display,
  work-area placement, auto-hide mouse behavior, and launching pinned apps.
- `ControlCenterWindow` and `ControlCenterViewModel` provide pin/unpin and
  monitor/position/auto-hide settings.
- `DockPlacementCalculator` and `PinnedApplicationPathValidator` are
  platform-neutral helpers with tests. Launch paths are checked again at launch.

**Still missing:** running-app indicators, icon extraction, drag/drop, rich
animations, and Windows/DPI/taskbar behavior validation. Path checks do not
verify executable signatures.

### Phase 7 — Orbit Notifications

**Status: partial; enablement and dismissal/close MVP repairs implemented.**

- `NotificationService` provides bounded, newest-first, in-memory history,
  categories, timestamps, dismiss, clear, and events.
- New Island preview notifications are only added to history when
  `EnableNotifications` is true.
- `NotificationWindow.xaml(.cs)` provides per-item dismissal, clear, close,
  Escape handling, and empty-list state.
- Tray access explicitly re-enables notifications when opening the list.

**Still missing:** notification history persistence and capture of third-party
Windows notifications. Runtime UI and notification-area behavior are untested.

### Phase 8 — Orbit Widgets

**Status: partial; placement and disabled-state cleanup improved.**

- `WidgetWindow.xaml(.cs)` shows time/power data and uses
  `WidgetPlacementCalculator` to fit the selected display work area.
- Timer, Island status subscription, and display event subscription are active
  only while enabled; they are removed on disable/close.
- Monitor selection is configurable.

**Still missing:** configurable/multiple widget framework and Windows
multi-monitor/DPI verification.

### Phase 9 — Settings and Themes

**Status: partial; shared palette and corruption recovery implemented in source.**

- Dark/light resources are in `Themes/OrbitTheme.Dark.xaml` and
  `Themes/OrbitTheme.Light.xaml`, merged from `App.xaml`, and replaced when
  `App.ApplyTheme` runs.
- Window surfaces/text use shared dynamic resources; some non-palette effects
  such as shadows remain fixed.
- Invalid settings prompt the user before recovery. On consent, the existing
  file is copied to a timestamped unique backup, then defaults are saved.
- Hotkey shortcuts are parsed strictly. A replacement is registered before the
  prior hotkey is removed, so a registration conflict leaves the previous
  shortcut active. Any hotkey IDs that cannot be removed during replacement
  are tracked and reported for cleanup.
- Startup component construction is guarded so known platform/initialization
  failures are shown and partially initialized resources are cleaned up.
- Settings-write failures from tray actions are reported rather than escaping
  event handlers. Control Center and notification panels are clamped to the
  current work area, including smaller displays.
- Window event callbacks queued during shutdown check closed/disposed state
  before touching UI elements. Failed DDC/CI monitor cleanup remains retryable
  while the owning service instance is alive.

**Still missing:** settings schema migration/export/import, comprehensive
keyboard/accessibility review, and visual theme switching tests on Windows.

### Phase 10 — Installer and release readiness

**Status: missing.** No installer/uninstaller, code signing, updater, Windows
CI, release policy, or performance baseline exists. The present fixes do not
complete this phase.

## 3. Technical Architecture

### Entry point and lifecycle

- WPF entry: `src/Orbit.App/App.xaml` and `App.xaml.cs`.
- `App.OnStartup` takes a per-user named mutex, loads settings, offers recovery
  if settings are invalid, applies the theme, constructs Core services/windows,
  attaches power and window behavior, configures startup and hotkey, and creates
  the tray icon.
- Shutdown is explicit. `OnExit` and the tray Exit action invoke cleanup.
- `SingleInstanceGuard` is in
  `src/Orbit.Core/Services/SingleInstanceGuard.cs`; App derives the mutex name
  from the current Windows user SID in the `Local\` namespace.

### Services and communication

- `SettingsService`: validated copy-on-update settings and `SettingsChanged`.
- `JsonSettingsStore`: local JSON read/write and explicit backup.
- `IslandService`: status state/event source.
- `NotificationService`: locked in-memory notification list and
  `NotificationsChanged`.
- App passes shared service instances into windows/view models. Components
  communicate through events; WPF updates are dispatched to the UI thread when
  necessary.

### Windows APIs and background behavior

- Power: Kernel32 `GetSystemPowerStatus` and power messages; event driven, not
  continuous polling.
- Startup: `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
- Hotkey: `RegisterHotKey`/`UnregisterHotKey`.
- Audio: Core Audio COM; brightness: DXVA2/DDC-CI.
- Displays: Windows Forms `Screen` plus `SystemEvents.DisplaySettingsChanged`.
- Tray: Windows Forms `NotifyIcon`; app launch uses `Process.Start` with shell
  execution after path validation.
- Island and active Widgets each have minute-scale UI timers. Dock has a
  short auto-hide timer only when needed. Power state is event driven.
- Third-party notification listener is not present.

### Persistence, errors, lifecycle

- Settings are local JSON. Enum values serialize as strings. `Save` writes a
  temporary sibling file and replaces the target.
- Corruption recovery is explicit; it does not silently overwrite invalid
  user data. Backup and replacement failures are surfaced to the user.
- Settings, startup, hotkey, power, and app-launch failures have explicit
  message/status paths in current code. Windows-specific error paths are not
  exercised in Linux.
- Notification history and widget/window state are not persisted.
- Windows event subscriptions and timers are cleaned up on disable/close where
  relevant; App cleanup disposes the tray/power/window/hotkey resources and
  releases the mutex.

## 4. Current Feature Matrix

“Complete” means implemented and test-covered within the stated scope; it does
not imply Windows runtime verification. “Partial” means useful source exists
but meaningful behavior remains. Windows verification is separately called
out.

| Feature | Status | Relevant files | Dependencies | Still needed |
|---|---|---|---|---|
| Orbit Core state/settings | Complete within Core scope | `src/Orbit.Core/Models/*`, `src/Orbit.Core/Services/*` | .NET 10 | Migration, broader diagnostics |
| Single instance | Partial | `App.xaml.cs`, `SingleInstanceGuard.cs` | Windows named mutex/SID | Multi-process Windows test |
| Dynamic Island | Partial | `MainWindow.xaml(.cs)`, `Views/IslandViewModel.cs` | WPF, power integration | Windows UI/DPI/runtime test |
| Control Center | Partial | `ControlCenterWindow.*`, `Views/ControlCenterViewModel.cs` | WPF, COM, DXVA2 | Windows hardware/layout tests |
| Wi-Fi/Bluetooth | Partial | `ControlCenterWindow.*` | `ms-settings:` shell URI | Direct status/toggle or clear unsupported state |
| Volume | Partial | `Integrations/WindowsAudioService.cs` | Core Audio COM | Endpoint/callback Windows testing |
| Brightness | Partial | `Integrations/WindowsBrightnessService.cs` | DXVA2/DDC-CI hardware | Multi-display and hardware testing |
| Battery/power | Partial | `Integrations/WindowsPowerMonitor.cs`, Core status | Kernel32/window messages | Windows device testing |
| Dock positioning/auto-hide | Partial | `DockWindow.*`, `DockPlacementCalculator.cs` | WPF, Windows Forms display info | Windows DPI/taskbar/edge test |
| Pinned apps | Partial | `ControlCenterWindow.*`, `PinnedApplicationPathValidator.cs` | File system, ShellExecute | Windows `.lnk`/launch tests; signature policy |
| Running app indicators | Missing | — | Win32 process/window tracking | Implement if retained in scope |
| Notifications | Partial | `NotificationService.cs`, `NotificationWindow.*`, `App.xaml.cs` | WPF; NotifyIcon for balloons | Persistent history and Windows runtime test |
| Third-party notifications | Blocked/not implemented | — | Windows package identity/consent model | Separate packaging/permission design |
| Widgets | Partial | `WidgetWindow.*`, `WidgetPlacementCalculator.cs` | WPF, display events | Windows multi-monitor/DPI test, widget framework |
| Settings persistence/recovery | Partial | `JsonSettingsStore.cs`, `SettingsService.cs`, `App.xaml.cs` | Local filesystem | Schema migrations, recovery UI runtime test |
| Shared themes | Partial | `App.xaml`, `App.xaml.cs`, `Themes/*.xaml`, window XAML | WPF resources | Verify all states/windows visually on Windows |
| Startup | Partial | `WindowsStartupManager.cs`, `StartupCommandFormatter.cs`, `App.xaml.cs` | HKCU registry | Windows registry/failure/restart testing |
| Hotkey | Partial | `HotKeyShortcutParser.cs`, `App.xaml.cs` | Win32 RegisterHotKey | Conflict/replacement/cleanup Windows testing |
| Installer/release | Missing | — | Packaging/signing/CI | Design and implement release pipeline |

## 5. Build and Test Status

Environment: Linux Codespaces with .NET SDK 10.0.403. The WPF project was
cross-built; it was not launched.

Latest successful commands:

```sh
dotnet build Orbit.Desktop.slnx -p:EnableWindowsTargeting=true
```

Result: **Build succeeded; 0 warnings, 0 errors.** Core, tests, and WPF App
compiled successfully (`Orbit.App` target `net10.0-windows`).

```sh
dotnet test Orbit.Desktop.slnx -p:EnableWindowsTargeting=true --no-build
```

Result: **43 passed, 0 failed, 0 skipped.** Tests are automated xUnit tests
for Core/helper logic only. Coverage includes settings persistence and
corruption backup, notification enablement/dismiss/clear, single-instance
mutex behavior, Dock/widget geometry, pinned path validation, hotkey parsing,
and startup command formatting.

An intermediate build during this work exposed a duplicate exception handler
and a nullable-reference warning. Both were corrected; the final build above
completed with zero warnings and zero errors.

NuGet vulnerability check:

```sh
EnableWindowsTargeting=true dotnet list Orbit.Desktop.slnx package --vulnerable --include-transitive
```

Result: **No vulnerable packages reported** for App, Core, or Core.Tests using
the configured NuGet source. This is limited to the package advisory data
available from that source and is not a general security audit.

No WPF feature or Windows integration was run. Linux cannot validate WPF
rendering/window lifecycle, Win32 mutex/hotkey behavior, COM audio, DXVA2,
registry startup, NotifyIcon, shell launching, power broadcasts, display/DPI,
or Windows 10/11 compatibility. Those require real Windows 10 and Windows 11
systems; audio, brightness and battery also require appropriate hardware.

## 6. Bugs and Technical Debt

- **Windows runtime remains unverified.** Cross-compilation does not establish
  that any Win32/COM/registry/WPF behavior works on Windows.
- **Control Center gaps:** Wi-Fi/Bluetooth only open Settings; not actual radio
  status/toggles. Expand/collapse and accessibility review remain.
- **Audio:** current default output endpoint switching while the panel stays
  open is not handled.
- **Brightness:** only the first supported physical DDC/CI monitor is selected;
  many laptop panels will not support this API. Unsupported hardware must
  remain clearly unavailable, not simulated.
- **Dock:** no running-app indicators or icon extraction. Multi-monitor/DPI,
  taskbar overlap, edge reveal, and `.lnk` ShellExecute behavior need Windows
  testing. Path validation checks full path, extension, and existence; it does
  not establish publisher/signature trust.
- **Notifications:** memory-only; no third-party Windows notification capture.
  Subscriber exceptions may propagate from service events.
- **Widgets:** this is one time/power card, not a configurable widget system.
- **Settings:** no migration strategy. Recovery only handles the explicitly
  recognized invalid-data/JSON/argument cases in startup; filesystem access
  errors are reported separately. Actual corruption/recovery UX needs Windows
  testing.
- **Startup/hotkey/single instance:** source paths and Core helpers are tested,
  but real registry, named mutex, global shortcut conflict, rollback, and
  shutdown behavior require Windows verification.
- **Startup/runtime error handling:** known startup and cleanup failures are
  surfaced, but Windows failure paths and partial-construction cleanup have
  not been executed on Windows.
- **Release:** no installer, signing, updater, Windows CI, or uninstall cleanup.
- **Performance/security:** no measurements. Pinned executable signatures are
  not checked; only local settings are stored and no cloud service is used.

## 7. Remaining Work — Prioritized

### Must fix before MVP acceptance

- [ ] Run the implemented fixes on Windows: second-instance exit, notification
  enable/disable, item dismissal/close/Escape, Dock auto-hide and all positions,
  pin/unpin and launch, Widget enable/disable, hotkey conflict/replacement,
  startup rollback, live theme switch, and corruption recovery.
- [ ] Confirm Orbit surfaces close/disable and release timers/event subscriptions
  without stale windows or duplicate tray icons.
- [ ] Confirm settings survive restart and the user's invalid settings backup
  remains intact after recovery.
- [ ] Decide whether history persistence is required for MVP; current behavior
  is session-only.
- [ ] Add actual Windows integration/UI tests or a documented manual test
  checklist after runtime findings.

### Must implement before Windows testing / broader MVP

- [ ] Decide expected Wi-Fi/Bluetooth scope; either use supported APIs with
  truthful unsupported states or clearly label actions as Settings shortcuts.
- [ ] Improve Dock shell/taskbar behavior and validate edge reveal on each
  orientation/monitor/DPI configuration.
- [ ] Define whether pinning `.lnk` files is supported; test target launch and
  invalid/deleted paths.
- [ ] Decide if direct Windows notification ingestion is in scope. It is not
  implemented and may require package identity and consent.
- [ ] Decide how to handle settings schema upgrades and registry values that
  differ from the expected Orbit command.

### Must fix before release

- [ ] Installer/uninstaller, signing, versioning, upgrade and app-data policy.
- [ ] Windows 10/11 CI and test matrix.
- [ ] Settings migration/recovery policy and startup cleanup on uninstall.
- [ ] Accessibility/high-contrast review and user-facing diagnostic/logging
  strategy.
- [ ] Security review of process launch, registry, P/Invoke, COM, and settings.
- [ ] Measure idle/active CPU and RAM on target hardware.
- [ ] Review license and redistribution obligations.

### Optional future improvements

- [ ] Running application indicators, Dock icon extraction, drag/drop pinning.
- [ ] More widget types and widget configuration.
- [ ] Notification persistence and supported Windows notification integration.
- [ ] Audio endpoint rebinding, per-display brightness, localization, settings
  import/export, updater.

## 8. Performance

**Not measured.** Idle RAM, idle CPU, active RAM, and active CPU are all
**Not measured**. No performance claim for 4 GB/older i3 hardware is supported.

Known background work: minute-aligned Island timer; Widgets minute timer only
while enabled; native power/display/time events; a 500 ms Dock hide timer only
while the Dock awaits auto-hide. The tray and hotkey are event driven. WPF
transparency, shadows, additional windows, and COM integrations remain
performance risks until measured.

## 9. Git and Repository Status

- Branch: `main`; upstream: `origin/main`.
- HEAD: `85d932ac472bec733c59f89b517087c43a8ac1d9`
  (`Add Orbit Desktop implementation and technical handover`, 2026-11-27).
- The prior approved audit found local HEAD and `origin/main` matched and all
  then-tracked implementation files existed remotely. Since that audit, this
  task has made local changes only.
- Current worktree is **not clean**. The repair implementation and updated
  handover are local, modified/untracked, and not safely preserved on GitHub.
- No commit, push, reset, clean, publish, or deployment was performed.

Modified tracked files:

```text
PROJECT_HANDOVER.md
PROJECT_CONTEXT.md
src/Orbit.App/App.xaml
src/Orbit.App/App.xaml.cs
src/Orbit.App/ControlCenterWindow.xaml
src/Orbit.App/ControlCenterWindow.xaml.cs
src/Orbit.App/DockWindow.xaml
src/Orbit.App/DockWindow.xaml.cs
src/Orbit.App/Integrations/OrbitTrayIcon.cs
src/Orbit.App/Integrations/WindowsAudioService.cs
src/Orbit.App/Integrations/WindowsBrightnessService.cs
src/Orbit.App/Integrations/WindowsStartupManager.cs
src/Orbit.App/MainWindow.xaml
src/Orbit.App/MainWindow.xaml.cs
src/Orbit.App/NotificationWindow.xaml
src/Orbit.App/NotificationWindow.xaml.cs
src/Orbit.App/Views/ControlCenterViewModel.cs
src/Orbit.App/WidgetWindow.xaml
src/Orbit.App/WidgetWindow.xaml.cs
src/Orbit.Core/Models/OrbitSettings.cs
src/Orbit.Core/Services/JsonSettingsStore.cs
src/Orbit.Core/Services/NotificationService.cs
src/Orbit.Core/Services/SettingsService.cs
tests/Orbit.Core.Tests/IslandServiceTests.cs
tests/Orbit.Core.Tests/SettingsServiceTests.cs
```

Untracked implementation files:

```text
src/Orbit.App/Themes/OrbitTheme.Dark.xaml
src/Orbit.App/Themes/OrbitTheme.Light.xaml
src/Orbit.Core/Services/DockPlacementCalculator.cs
src/Orbit.Core/Services/HotKeyShortcutParser.cs
src/Orbit.Core/Services/IslandPlacementCalculator.cs
src/Orbit.Core/Services/PinnedApplicationPathValidator.cs
src/Orbit.Core/Services/SingleInstanceGuard.cs
src/Orbit.Core/Services/StartupCommandFormatter.cs
src/Orbit.Core/Services/WidgetPlacementCalculator.cs
tests/Orbit.Core.Tests/DockAndPinnedApplicationTests.cs
```

## 10. Exact Next Steps

1. Review the local diff and keep it uncommitted until approved:

   ```sh
   git status --short --branch
   git diff --check
   git diff
   ```

2. On a Windows 10 machine, build and test:

   ```powershell
   dotnet build Orbit.Desktop.slnx
   dotnet test Orbit.Desktop.slnx
   dotnet run --project src/Orbit.App/Orbit.App.csproj
   ```

3. Execute a manual matrix: start a second process; toggle notifications and
   dismiss individual entries; test Dock bottom/left/right, auto-hide and each
   monitor; add/remove and launch `.exe`/`.lnk`; disable/re-enable Widgets;
   trigger valid/invalid/conflicting hotkeys; toggle startup and simulate
   registry failure; switch themes in each window; corrupt a disposable test
   settings file and confirm recovery preserves the original backup.
4. Repeat relevant UI/display/power checks on Windows 11, and test hardware
   features only on machines that support them. Record OS, DPI, display and
   hardware conditions; do not infer unsupported hardware support.
5. Fix any runtime regressions and update this report with observed results.
   Then handle the remaining release items in Section 7. Do not commit or push
   unless separately authorized.
