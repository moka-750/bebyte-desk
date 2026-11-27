# Orbit Desktop Project Context

Last updated: 2026-11-27 (Stages 1-10 implemented in source; Windows validation pending)

## What this project is

Orbit Desktop is a lightweight, free, open-source Windows desktop enhancement
layer inspired by selected iOS/macOS interface features. It coexists with
Windows Explorer and the Windows shell. It must never replace or modify Windows
shell files.

The planned product includes Orbit Core, Island, Center, Notifications, Dock,
Widgets, and Settings/Themes. It should work offline and minimize idle CPU/RAM.
Windows 10 and Windows 11 devices with 4 GB RAM and older Intel Core i3
processors are target hardware, not a performance guarantee. Performance has
not been measured.

## Architecture and technologies

- **Language/runtime:** C# / .NET 10.
- **Desktop UI:** WPF in `Orbit.App`, targeting `net10.0-windows`.
- **Core:** `Orbit.Core` targets `net10.0`; holds validated settings, immutable
  status snapshots, state-change events, and JSON persistence.
- **Windows integration:** App-only classes in `src/Orbit.App/Integrations`.
  Core remains platform-neutral.
- **Settings storage:** JSON at
  `%LOCALAPPDATA%/Orbit Desktop/settings.json`; no SQLite.
- **Solution:** `Orbit.Desktop.slnx` includes App, Core, and Core.Tests.
- **Dependencies:** App/Core have no third-party package dependencies.
  Core.Tests uses xUnit and the .NET test SDK. WPF and Windows Forms are
  framework features; Windows Forms is currently used for the notification
  area icon.
- **Configuration:** Island, Control Center, notifications, animation,
  position, scale, theme, and startup preference are configurable.

## Current file structure

```text
.
├── .gitignore
├── AGENTS.md
├── Orbit.Desktop.slnx
├── PROJECT_CONTEXT.md
├── README.md
├── src
│   ├── Orbit.App
│   │   ├── App.xaml
│   │   ├── App.xaml.cs
│   │   ├── AssemblyInfo.cs
│   │   ├── ControlCenterWindow.xaml
│   │   ├── ControlCenterWindow.xaml.cs
│   │   ├── Integrations
│   │   │   ├── OrbitTrayIcon.cs
│   │   │   ├── OrbitWindowBehavior.cs
│   │   │   ├── WindowsAudioService.cs
│   │   │   ├── WindowsBrightnessService.cs
│   │   │   ├── WindowsPowerMonitor.cs
│   │   │   └── WindowsStartupManager.cs
│   │   ├── MainWindow.xaml
│   │   ├── MainWindow.xaml.cs
│   │   ├── Orbit.App.csproj
│   │   └── Views
│   │       ├── ControlCenterViewModel.cs
│   │       └── IslandViewModel.cs
│   └── Orbit.Core
│       ├── Models
│       │   ├── OrbitNotification.cs
│       │   ├── OrbitSettings.cs
│       │   └── OrbitStatus.cs
│       ├── Services
│       │   ├── ISettingsStore.cs
│       │   ├── IslandService.cs
│       │   ├── JsonSettingsStore.cs
│       │   └── SettingsService.cs
│       └── Orbit.Core.csproj
└── tests
    └── Orbit.Core.Tests
        ├── IslandServiceTests.cs
        ├── Orbit.Core.Tests.csproj
        └── SettingsServiceTests.cs
```

`.gitignore` excludes generated .NET `bin/` and `obj/` outputs. No CI workflow,
installer, or packaging project exists. The original `Class1.cs` template
placeholder was removed after confirming there were no consumers.

## Stage status

### Stage 1 — Architecture and Orbit Core: implemented

- Typed theme/position settings, validated scale and enum values, and
  independent Island, Control Center, and notification enablement.
- Immutable status snapshots and a thread-safe `IslandService` with state
  change events for expansion, time, battery/AC power, and notification
  previews.
- Local JSON settings store and `SettingsService`; settings writes use a
  temporary sibling file and replacement.
- Seven xUnit tests cover state transitions, battery input, settings
  validation/persistence, and independent component settings.

### Stage 2 — Dynamic Island: implemented; Windows UI validation pending

- Borderless, topmost, non-activating WPF Island with a dark translucent
  glass-style surface and left/center/right top positioning.
- Collapsed/expanded state with a short easing animation that can be disabled.
- Local time/date, battery percentage and power/charging label, and an in-app
  notification preview card.
- Reads theme, scale, position, animation, and notification settings.
- Refreshes at the next minute boundary and on Windows system time-change
  events. The minute timer is UI-dispatcher based; it does not poll rapidly.
- The visual surface is translucent WPF, not native Acrylic or guaranteed
  backdrop blur.

### Stage 3 — Windows system integration: implemented in source; Windows
runtime validation pending

- `WindowsPowerMonitor` calls `GetSystemPowerStatus` initially and on
  `WM_POWERBROADCAST` status/resume messages; there is no battery polling.
- `WindowsStartupManager` writes/removes a quoted command under the current
  user's `Software\Microsoft\Windows\CurrentVersion\Run` key. No elevation or
  machine-wide registry change is used.
- `OrbitWindowBehavior` applies `WS_EX_TOOLWINDOW` and `WS_EX_NOACTIVATE`,
  maintains topmost placement, and responds to display-setting changes.
- `OrbitTrayIcon` lets the user toggle the Island, open the Control Center, or
  exit Orbit. Closing the Island window hides it instead of terminating or
  trapping the app.
- Orbit-generated previews can use the native notification-area balloon
  (`NotifyIcon.ShowBalloonTip`) when notifications are enabled.
- Event subscriptions, tray icon/menu, audio callbacks, and monitor handles
  are disposed through their owning lifecycle.
- No Windows shell files or shell settings are modified.

### Stage 4 — Orbit Control Center: implemented in source; Windows hardware
validation pending

- Separate dark glass-style Control Center window with power information,
  component toggles, startup option, animation/theme/scale/position settings,
  and an Exit Orbit action.
- Master output volume uses the Windows Core Audio endpoint-volume COM API and
  subscribes to endpoint volume-change callbacks. It controls the current
  default output endpoint.
- Brightness uses documented DXVA2 DDC/CI physical-monitor APIs. The slider is
  enabled only if a display reports support; the current implementation selects
  the first supported physical monitor.
- Wi-Fi, Bluetooth, display, and sound actions launch native `ms-settings:`
  pages. They do not claim to toggle radio state directly.
- Settings are persisted locally. Scale and DDC/CI brightness are committed
  on user release/key input rather than writing/changing on every slider
  movement.

### Stages 5-10 — Notifications, Dock, Widgets, shortcuts, themes, and settings:
implemented in source; Windows runtime validation pending

- Added a bounded, thread-safe `NotificationService` with categories, timestamps,
  newest-first history, dismiss/clear operations, and change events.
- Added a separate Notifications window and tray menu entry. Orbit-generated
  Island previews are also published into central local notification history.
- Added optional Dock and Widgets components with settings for dock position,
  auto-hide preference, pinned application records, and safe `Process.Start`
  launching. Dock, widget, and notification components close through their
  lifecycle and remain disableable independently.
- Added configurable `Alt+C`-style Control Center registration using
  `RegisterHotKey`, with settings-change re-registration and explicit conflict
  reporting. Parsing supports Alt, Ctrl, Shift, Win, and letter keys.
- Extended the settings schema with independent component flags, dock settings,
  pinned applications, schema version, and activation shortcut. JSON persistence
  remains local and atomic.
- Expanded Control Center settings UI for Dock position, Dock auto-hide,
  Widgets, and shortcut configuration.
- Incoming notifications from third-party apps remain intentionally
  unsupported because this unpackaged WPF app has no packaged notification
  identity or consent model.

## Incomplete work, known issues, and limitations

- **Incoming Windows notifications:** Notifications from other apps are not
  captured. Windows notification listening requires packaged-app identity,
  declared capability, and user consent; this unpackaged WPF app does not have
  that path. Current previews are Orbit-generated local state only. The balloon
  bridge is outbound and follows Windows notification-area settings.
- **Brightness:** Only the first enumerated DDC/CI-capable physical monitor is
  controlled. Many built-in laptop displays do not expose this API; software
  brightness support for those devices is not implemented. No compatible
  monitor is reported as unavailable rather than simulated.
- **Audio:** Only the current default render endpoint is controlled. A default
  endpoint switch while Control Center remains open is not tracked; close and
  reopen the panel to bind to the new endpoint.
- **Windows 10/11 differences:** Code targets both and uses common Win32/Core
  Audio/Settings URI paths, but the URIs and hardware behavior have not been
  tested on either OS. Validate both versions.
- **Performance:** No measurement on 4 GB / older i3 hardware. Idle activity is
  limited to a minute-aligned time refresh plus native event subscriptions.
  Volume changes are user-driven; DDC/CI writes happen on user commit. WPF
  process RAM and animation costs remain unmeasured.
- **Error behavior:** Corrupt/unreadable settings produce a startup error
  rather than silently replacing the user's settings. Native system failures
  are reported in the UI or with a warning dialog where implemented.
- No installer, updater, single-instance protection, CI workflow, or
  performance baseline.
- Worktree includes untracked project files from the initial checkout; README
  is modified. Inspect `git status` before changes. No files have been
  committed.

## Last verified build and test results

Environment: Ubuntu 24.04 in Codespaces, .NET SDK 10.0.403.

Full Windows-targeted cross-build:

```sh
dotnet build Orbit.Desktop.slnx -p:EnableWindowsTargeting=true
```

**Passed**, 0 warnings and 0 errors. App compiled for `net10.0-windows`.

Core tests:

```sh
dotnet test Orbit.Desktop.slnx -p:EnableWindowsTargeting=true
```

**Passed**, 7 passed, 0 failed, 0 skipped. The test project exercises Core
only. No WPF window was launched and no Windows API was executed. Cross-building
does not verify XAML appearance, COM/P/Invoke signatures at runtime, monitor
compatibility, registry behavior, notification behavior, or shutdown cleanup.

## Required Windows verification

On Windows 10 and Windows 11 with the .NET 10 SDK:

1. Run `dotnet build Orbit.Desktop.slnx` and
   `dotnet test Orbit.Desktop.slnx`.
2. Launch with `dotnet run --project src/Orbit.App/Orbit.App.csproj`; verify
   collapsed/expanded Island, time/date rollover, all positions, scale, light
   and dark contrast, and animations on/off.
3. On a battery device, unplug/reconnect AC and verify percentage, charging,
   and power-state updates without waiting for a polling interval. Also test a
   desktop/no-battery system.
4. Toggle **Start Orbit with Windows** on and off; verify only
   `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\OrbitDesktop` changes
   and is removed when disabled.
5. Toggle Island and Control Center independently. Confirm Alt+F4 hides the
   Island, tray restores it/opens Center, and Exit Orbit removes the overlay
   and tray icon without changing Explorer/shell behavior.
6. Change display resolution/primary display and verify position. Check
   non-activation, topmost behavior, and alt-tab/taskbar presence.
7. Change master output volume in Orbit and Windows; verify callbacks. Change
   the default output device and determine whether closing/reopening suffices.
8. Test brightness only on a display that reports DDC/CI support; verify the
   UI is disabled with a clear unavailable message on unsupported displays.
9. Verify Wi-Fi/Bluetooth buttons open the correct Windows Settings pages and
   that Orbit does not claim to directly toggle either radio.
10. Trigger an Orbit notification preview through a real producer when one is
    added; verify notification-area balloon behavior and Windows notification
    settings. Do not treat this as cross-app notification capture.
11. Exit while controls are open; verify COM callbacks and physical monitor
    handles are released and relaunch works.

Do not claim Windows 10/11 or low-end performance support until these checks
and measurements are completed.

## Handover plan: Stages 5, 6, and 7

### Stage 5 — Orbit Notifications

- Decide whether the supported scope is Orbit-generated notifications only or
  incoming notifications from other apps.
- If incoming notification access remains desired, evaluate packaged/MSIX
  identity, capabilities, consent UX, Windows-version support, and privacy
  implications before implementation. Do not bypass Windows permission
  boundaries.
- Add a real notification producer, preview lifecycle/clear behavior, and
  focused tests. Keep local-only operation and component enablement.

### Stage 6 — Orbit Dock and Widgets

- Design Dock and Widgets as optional, separate WPF components with explicit
  enable/disable settings and lifecycle cleanup.
- Integrate with documented Windows APIs and normal app/window behavior.
  Never replace or patch the taskbar, Explorer, or other shell files.
- Keep widgets event-driven and offline; measure idle CPU/RAM on target
  hardware before claiming low-end performance.

### Stage 7 — Settings/Themes, packaging, and release readiness

- Consolidate settings UX, accessibility/keyboard behavior, theme consistency,
  settings schema versioning/migration, and component-level diagnostics.
- Add a Windows installer/uninstaller only after startup registry cleanup,
  app-data retention/removal policy, signing, and upgrade behavior are defined.
- Add Windows CI only with a deliberate usage budget. Complete Windows 10/11
  and target-hardware testing, security review, performance measurement, and
  licensing/release checks before any release.

## Instructions for the next AI assistant

Read this file and `AGENTS.md`; inspect the worktree before editing. Treat
untracked project files as user work and do not overwrite or discard them.
Implement only the agreed milestone. Do not add paid APIs, cloud requirements,
unnecessary dependencies, or shell replacement behavior. Build/test each stage
and report actual results. Clearly distinguish cross-compilation from Windows
runtime testing. Update this context at each significant milestone. Do not
commit, push, publish, or deploy unless explicitly authorized.
