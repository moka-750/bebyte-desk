# Orbit Desktop — Technical Handover

Inspection/update date: 2026-11-27
Repository: `moka-750/bebyte-desk`
Scope: implementation review, documentation corrections, and narrowly scoped
reliability fixes for the source on `main`, plus a self-contained Windows x64
preview build workflow. No public GitHub Release is part of this work.

### How status labels are used

- **Implemented in source** means code for the behavior exists; it does not
  prove the behavior works on Windows.
- **Automated tests passed** refers only to the listed tests and test
  environment. Current automated tests exercise Core and platform-neutral
  helpers, not WPF windows or native Windows integrations.
- **Windows runtime verified** is reserved for behavior actually run on a
  Windows 10/11 machine. No Windows runtime test has been performed for this
  report.
- **Not implemented** means the current repository has no implementation for
  the stated capability.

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
  and helpers. Current Core suite: 45 passing tests after the audit fixes.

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

**Status: partial.** A Windows x64 workflow runs automated tests, publishes a
self-contained single-file Release build, and uploads a 30-day Actions
artifact. There is no installer/uninstaller, code signing, updater, release
policy, Windows runtime test suite, or performance baseline. The workflow
does not launch the application.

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

Result: **45 passed, 0 failed, 0 skipped.** Tests are automated xUnit tests
for Core/helper logic only. Coverage includes settings persistence and
corruption backup, notification enablement/dismiss/clear, single-instance
mutex behavior, Dock/widget geometry, pinned path validation, hotkey parsing,
startup command formatting, settings-path error handling, and temporary-file
cleanup after a failed settings replacement.

An earlier intermediate build exposed a duplicate exception handler and a
nullable-reference warning. Both were corrected before the final clean build.
This audit also refreshed cached extended window styles with
`SetWindowPos(SWP_FRAMECHANGED)` after `SetWindowLongPtr`.
The first single-file publish exposed IL3000 in `WindowsStartupManager`; it now
resolves the framework-dependent assembly path through `AppContext.BaseDirectory`.
The final publish completed without warnings.

Release build and automated tests:

```sh
dotnet build Orbit.Desktop.slnx --configuration Release -p:EnableWindowsTargeting=true
dotnet test Orbit.Desktop.slnx --configuration Release -p:EnableWindowsTargeting=true --no-build
```

Result: **Build succeeded with 0 warnings and 0 errors; 45 tests passed, 0
failed, 0 skipped.**

Windows x64 self-contained single-file publish from Linux Codespaces:

```sh
dotnet publish src/Orbit.App/Orbit.App.csproj --configuration Release --runtime win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableWindowsTargeting=true
```

Result: **Publish succeeded with 0 warnings.** Output is
`src/Orbit.App/bin/Release/net10.0-windows/win-x64/publish/Orbit.App.exe`,
173,138,540 bytes (165.12 MiB). `file` identifies it as a PE32+ x86-64
Windows GUI executable. The publish folder also contains optional PDB debug
symbols; no DLL or JSON runtime sidecars were present. The EXE is
self-contained and single-file, but it was not run on Windows. The generated
output is ignored by Git.

The GitHub Actions Windows runner also completed successfully (run
`46035337962`): 45 tests passed, the executable was 173,139,056 bytes, and the
`Orbit-Desktop-win-x64` artifact was uploaded. The workflow did not launch the
app; this is not Windows 10/11 runtime verification.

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
- **Audit fixes in current source:** `JsonSettingsStore` no longer treats
  arbitrary filesystem errors as first-run defaults; failed settings
  replacement cleans up its temporary file and reports cleanup failures.
  `OrbitWindowBehavior` applies changed extended styles with `SetWindowPos`.
  The settings regressions have automated tests; the Win32 change requires
  Windows runtime verification.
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
- **Release:** the Windows artifact workflow is configured; there is no
  installer, signing, updater, Windows runtime test suite, or uninstall cleanup.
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
- [ ] Expand the build workflow into a Windows 10/11 runtime test matrix; the
  current workflow builds/tests and uploads an artifact but does not launch it.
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

- Repository: `moka-750/bebyte-desk`; branch: `main`; upstream: `origin/main`.
- The baseline reviewed for this audit was commit `72b4be6`
  (`Repair Orbit MVP reliability gaps`). The handover, audit, and source
  corrections are committed to and pushed on `main`; no release was created.
- Check the exact revision and clean status with `git log -1 --oneline` and
  `git status --short --branch`.

## 10. Exact Next Steps

Run the following on separate Windows 10 and Windows 11 machines or VMs with
the .NET 10 SDK. Record the OS build, display arrangement, DPI scaling,
hardware, and exact result. Do not treat cross-compilation as a runtime pass.

1. Build, run the automated tests, then launch the app:

   ```powershell
   dotnet build Orbit.Desktop.slnx
   dotnet test Orbit.Desktop.slnx
   dotnet run --project src/Orbit.App/Orbit.App.csproj
   ```

2. Single instance and lifecycle: start Orbit twice under the same user; verify
   the second instance exits without adding another tray icon or window. Exit
   from the tray and Control Center; relaunch; close the Island with Alt+F4;
   verify it hides instead of terminating. Exit while the Control Center,
   Notifications, Dock, and Widget are open, then relaunch and check for stale
   tray icons, hotkeys, timers, or display-event behavior.
3. Displays and DPI: test one monitor, two monitors with different scale
   factors, a monitor left of the primary (negative coordinates), and a
   monitor above/below it. Test 100%, 125%, 150%, and 200% scaling; move the
   primary display; connect/disconnect a monitor; change resolution and
   orientation. Check Island, Dock, Widget, Control Center, and Notifications
   bounds against each work area and the Windows taskbar; verify hot-edge
   reveal and no persistent taskbar obstruction.
4. Dock: test Bottom/Left/Right on each selected display, auto-hide on/off,
   mouse reveal and delayed hide, zero/one/many pinned entries, reorder,
   remove, relaunch after restart, valid/deleted `.exe` and `.lnk` targets,
   and safe behavior when the saved display is disconnected.
5. Widget and Island: disable/re-enable each independently; confirm the
   Widget's minute timer and status/display subscriptions stop while disabled.
   Test the single time/power card on battery and AC, then on a desktop without
   a battery. Check Island positions, scale, expansion, animations, local-time
   update at minute boundaries, sleep/resume, and the system time-change event.
6. Audio: change the default output endpoint, adjust Orbit volume, adjust the
   Windows volume flyout, and verify values/callbacks remain synchronized.
   Unplug/replug devices and close the Control Center during active volume
   changes. Confirm unsupported/no-endpoint states are explicit and closing
   the panel releases the COM callback.
7. Brightness: test a DDC/CI-capable external display and a display without
   DDC/CI. Confirm the slider is disabled with an explicit reason when
   unsupported. On capable hardware, verify range endpoints and committed
   values; remove/reconnect the display and close the panel during/after
   updates. Do not infer laptop internal-panel support.
8. Hotkeys: test the default chord, a valid replacement, malformed input, a
   chord already owned by another app, a conflicting replacement while the
   previous chord is active, and repeated failed registration. Confirm any
   still-registered chord is tracked and removed at exit; ensure opening the
   Control Center and disabling/re-enabling it behaves consistently.
9. Startup: toggle Start with Windows on/off; inspect only
   `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\OrbitDesktop`. Verify
   the command for framework-dependent and published executable launches,
   restart/sign-in behavior, stale command correction, and registry
   permission/error rollback without modifying machine-wide keys.
10. Notifications: publish Orbit notification previews; test enabled/disabled,
    category/time display, capped newest-first history, per-item dismissal,
    Clear, Close, Escape, empty state, tray balloon, re-enable, and window
    shutdown while notifications change. Verify history is memory-only and
    that third-party Windows notifications are not represented as supported.
11. Settings and themes: change all settings, restart, and verify persistence.
    Test light/dark resources on every window and button state. With a
    disposable profile, test malformed JSON, unsupported schema/enum values,
    a missing settings file, inaccessible settings path, recovery consent,
    backup preservation, and recovery failure. Verify saving failures do not
    silently replace user settings or leave temporary files.
12. Power and Windows links: on a battery system unplug/reconnect AC and
    sleep/resume; compare reported percentage/charging state with Windows.
    On a desktop confirm truthful unavailable states. Verify Wi-Fi/Bluetooth
    buttons open the native Settings pages and do not claim direct toggling.
13. Native window behavior: verify the Island remains non-activating,
    topmost when enabled, hidden from Alt+Tab/taskbar as intended, and that
    style changes take effect after window creation. Check system notifications
    and mouse focus are not blocked.

Windows validation is incomplete until each applicable item is recorded on
both Windows versions. Hardware-only cases require the actual supported
devices; performance requires separate measured idle/active CPU and RAM runs.

After Windows validation, fix any runtime regressions and update this report
with observed results. Then handle the remaining release items in Section 7.
Do not publish a release as part of this Windows validation cycle.
