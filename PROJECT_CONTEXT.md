# Orbit Desktop Project Context

Last updated: 2026-11-27 (win-x64 preview workflow added; Windows runtime validation pending)

Status terms are intentionally separate: **implemented in source** means code
exists; **automated tests passed** refers only to the listed Core/helper tests;
**Windows runtime verified** requires an actual Windows run; **not
implemented** means the capability is absent. No Windows runtime validation or
performance measurement has been performed. See [DEEP_AUDIT.md](./DEEP_AUDIT.md)
for the evidence-based audit and Windows test matrix.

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
├── .github
│   └── workflows
│       └── windows-x64.yml
├── .gitignore
├── AGENTS.md
├── Orbit.Desktop.slnx
├── PROJECT_CONTEXT.md
├── README.md
├── src
│   ├── Orbit.App
│   │   ├── App.xaml(.cs)
│   │   ├── ControlCenterWindow.xaml(.cs)
│   │   ├── DockWindow.xaml(.cs)
│   │   ├── MainWindow.xaml(.cs)
│   │   ├── NotificationWindow.xaml(.cs)
│   │   ├── WidgetWindow.xaml(.cs)
│   │   ├── Integrations
│   │   ├── Themes
│   │   └── Views
│   └── Orbit.Core
│       ├── Models
│       └── Services
└── tests
    └── Orbit.Core.Tests
        ├── DockAndPinnedApplicationTests.cs
        ├── IslandServiceTests.cs
        └── SettingsServiceTests.cs
```

`.gitignore` excludes generated .NET `bin/` and `obj/` outputs. The Windows
x64 preview workflow is `.github/workflows/windows-x64.yml`; there is no
installer or packaging project. The original `Class1.cs` template placeholder
was removed after confirming there were no consumers.

## Stage status

### Stage 1 — Architecture and Orbit Core: implemented

- Typed theme/position settings, validated scale and enum values, and
  independent Island, Control Center, and notification enablement.
- Immutable status snapshots and a thread-safe `IslandService` with state
  change events for expansion, time, battery/AC power, and notification
  previews.
- Local JSON settings store and `SettingsService`; settings writes use a
  temporary sibling file and replacement.
- xUnit tests cover state transitions, battery input, settings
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

### Stages 5-10 — Notifications, Dock, Widgets, settings/themes, release
readiness: partially implemented; Windows runtime validation pending

- Notification history is bounded and in-memory. Orbit previews are only
  added while notifications are enabled; the window supports per-item
  dismissal, clear, close, Escape, and an empty state.
- Dock supports bottom/left/right placement, selected monitor, auto-hide,
  pinned-app add/remove, and path validation before launch. Running-app
  indicators and icon extraction are not implemented.
- Widgets use selected-monitor work-area placement. Timer/status/display
  subscriptions are activated only while enabled and removed on disable/close.
- Global shortcut parsing and registration replacement/conflict handling are
  implemented in source. A conflicting replacement keeps the old hotkey
  active; failed unregister cleanup is tracked. Real Win32 conflict and
  cleanup behavior is untested.
- Shared dark/light WPF resources are applied across the Orbit windows.
- Startup initialization now reports expected platform failures and cleans up
  partially initialized services. Tray-originated settings write failures are
  explicitly reported. Control Center and notification panels are constrained
  to the current work area.
- Audio and tray cleanup attempt all owned resources and report collected
  errors. Slider/service volume inputs reject non-finite values.
- Corrupt settings recovery asks for consent, preserves the existing file in a
  unique backup, then saves defaults.
- Per-user single-instance protection uses a SID-qualified named mutex.
- `JsonSettingsStore` treats only missing-file/missing-directory errors as
  first-run defaults. Other filesystem errors are surfaced. Failed atomic
  replacement attempts remove their temporary file; regression tests cover
  both behaviors.
- `OrbitWindowBehavior` refreshes cached extended styles with
  `SetWindowPos(SWP_FRAMECHANGED)`. This is based on the Win32 API contract
  and still requires Windows runtime validation.
- Phase 10 release readiness remains incomplete: a Windows x64 artifact
  workflow is configured, but there is no installer, updater, code signing,
  Windows runtime test suite, or performance baseline.
- Third-party Windows notifications remain unsupported; no package identity or
  consent-based listener is implemented.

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
- **Error behavior:** Invalid settings trigger a consent-based backup/recovery
  prompt. Native system failures are reported in the UI or with a warning
  dialog where implemented. Recovery has not been run on Windows.
- The Windows x64 workflow runs tests, publishes a self-contained single-file
  Release executable, and uploads an Actions artifact for 30 days. It does
  not run the app or verify Windows runtime behavior. There is no installer,
  updater, code signing, or performance baseline.
- Hosted run #46035337962 succeeded on a Windows runner: 45 tests passed and
  `Orbit.App.exe` (173,139,056 bytes) was uploaded in a 71,270,672-byte
  artifact. This validates the build pipeline, not the app's runtime behavior.
- The source and audit corrections are tracked on the repository's `main`
  branch on GitHub. Verify the current revision with `git log -1`.

## Last verified build and test results

Environment: Linux Codespaces, .NET SDK 10.0.403.

Release Windows-targeted cross-build:

```sh
dotnet build Orbit.Desktop.slnx --configuration Release -p:EnableWindowsTargeting=true
```

**Passed**, 0 warnings and 0 errors. App compiled for `net10.0-windows`.

Automated Core/helper tests:

```sh
dotnet test Orbit.Desktop.slnx --configuration Release -p:EnableWindowsTargeting=true --no-build
```

**Passed**, 45 passed, 0 failed, 0 skipped after the audit fixes. The test project exercises Core
and platform-neutral helper logic only. No WPF window was launched and no
Windows API was executed. Cross-building does not verify XAML appearance,
COM/P/Invoke signatures at runtime, monitor compatibility, registry behavior,
notification UI behavior, or shutdown cleanup.

Windows x64 self-contained single-file publish:

```sh
dotnet publish src/Orbit.App/Orbit.App.csproj --configuration Release --runtime win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableWindowsTargeting=true
```

**Passed** with 0 warnings. It produced
`src/Orbit.App/bin/Release/net10.0-windows/win-x64/publish/Orbit.App.exe`,
a PE32+ x86-64 Windows GUI executable of 173,138,540 bytes (165.12 MiB).
Only optional PDB debug-symbol files accompany it; there are no DLL/JSON
runtime sidecars. This Linux cross-publish does not execute or verify the
Windows application.

The NuGet advisory check
`EnableWindowsTargeting=true dotnet list Orbit.Desktop.slnx package --vulnerable --include-transitive`
reported no vulnerable packages for App, Core, or Core.Tests against the
configured source. This does not substitute for a broader security review.

## Required Windows verification

The detailed 13-group test matrix is maintained in
[PROJECT_HANDOVER.md](./PROJECT_HANDOVER.md#10-exact-next-steps). Run it on
both Windows 10 and Windows 11. It includes multi-monitor layouts and mixed
DPI, negative monitor coordinates, taskbar/edge placement, audio endpoint and
COM callback lifecycle, DDC/CI availability and disconnection, hotkey
conflicts, startup registry behavior, shutdown/relaunch, and notification
enablement/dismissal. Record OS build and hardware for every result; none of
these Windows runtime cases has been executed yet.

Do not claim Windows 10/11 or low-end performance support until these checks
and measurements are completed.

## Next milestone

- First validate the implemented MVP repairs on Windows 10/11 using the
  checklist above; fix runtime regressions before adding features.
- Then decide notification persistence, Wi-Fi/Bluetooth scope, settings
  migration, accessibility, and whether third-party notification capture is in
  scope.
- Release work still requires packaging/uninstall policy, signing, a Windows
  10/11 runtime test matrix, performance measurements, and security/licensing
  review. The current workflow only builds/tests and uploads a preview artifact.

## Instructions for the next AI assistant

Read this file and `AGENTS.md`; inspect the worktree before editing. Treat
untracked project files as user work and do not overwrite or discard them.
Implement only the agreed milestone. Do not add paid APIs, cloud requirements,
unnecessary dependencies, or shell replacement behavior. Build/test each stage
and report actual results. Clearly distinguish cross-compilation from Windows
runtime testing. Update this context at each significant milestone. Do not
commit, push, publish, or deploy unless explicitly authorized.
