# Orbit Desktop — Deep Technical Audit

**Audit date:** 2026-11-27
**Repository:** `moka-750/bebyte-desk`
**Reviewed baseline:** `72b4be6` (`Repair Orbit MVP reliability gaps`)
**Target:** Windows 10 and Windows 11; .NET 10
**Audit corrections:** included in the `main` branch commit that accompanies
this report. Check `git log -1` for the exact revision.

## Status vocabulary

These are separate evidence states, not synonyms:

- **Implemented in source:** code for the behavior exists and is wired to the
  app. This alone does not establish that it works on Windows.
- **Automated tests passed:** the listed automated test command completed
  successfully. Current tests target Orbit.Core and platform-neutral helpers;
  they do not launch WPF or call Windows APIs.
- **Windows runtime verified:** the behavior was actually run on a Windows
  10/11 system. **No Windows runtime verification was performed for this
  audit.**
- **Not implemented:** the repository contains no implementation for the
  capability. A link, model, or placeholder is not considered an
  implementation.

## 1. Scope and method

Reviewed the solution, project files, README and handover documentation, Core
models/services, App startup and shutdown, WPF windows/view models, Windows
integrations, and automated tests. The audit searched for unfinished
implementations, native API use, timers, event subscriptions, disposal paths,
and security-sensitive process/registry operations.

The code was built and its available tests were run in Ubuntu 24.04 with .NET
SDK 10.0.403. The WPF executable was not launched. No Windows registry, COM,
Win32, display, audio, brightness, battery, taskbar, tray, or input behavior
was executed. No performance measurements were taken.

This is a repository code audit, not a penetration test, accessibility
certification, or Windows compatibility certification.

## 2. Architecture and data flow

### Projects and entry point

- `Orbit.Desktop.slnx` contains `Orbit.App`, `Orbit.Core`, and
  `Orbit.Core.Tests`.
- `src/Orbit.App/Orbit.App.csproj` targets `net10.0-windows` with WPF and
  Windows Forms enabled. `src/Orbit.Core/Orbit.Core.csproj` targets `net10.0`.
- `App.xaml` sets explicit shutdown behavior and shared resource dictionaries.
  `App.xaml.cs` is the composition root: it acquires a per-user mutex, loads
  settings, applies the theme, creates windows/services, attaches Windows
  integrations, and disposes resources during exit.

### Core state and persistence

- `OrbitSettings` validates enums, scale, hotkey presence, display names, and
  pinned-application records.
- `SettingsService` serializes writes under a lock, exposes copies of the
  current settings, persists before publishing `SettingsChanged`, and copies
  pinned-app records to avoid callers mutating its internal list.
- `JsonSettingsStore` stores settings in
  `%LOCALAPPDATA%/Orbit Desktop/settings.json`. Writes use a sibling temporary
  file and replacement. Invalid settings can be backed up by an explicit
  recovery flow in `App.xaml.cs`; the app does not intentionally overwrite
  invalid data without consent.
- `IslandService` holds immutable status snapshots and raises `StatusChanged`.
  `NotificationService` holds at most 100 newest-first notifications in
  process memory; it is not persistent storage.

### Windows integrations

- `WindowsPowerMonitor` calls `GetSystemPowerStatus` initially and responds to
  power-broadcast/resume window messages. It does not poll battery state.
- `WindowsStartupManager` reads and writes only the current user's
  `Software\Microsoft\Windows\CurrentVersion\Run\OrbitDesktop` value. Startup
  command quoting is factored into `StartupCommandFormatter`.
- `OrbitWindowBehavior` applies `WS_EX_TOOLWINDOW` and `WS_EX_NOACTIVATE` and
  refreshes cached style state with `SetWindowPos(SWP_FRAMECHANGED)`.
- `App.xaml.cs` registers the global hotkey with `RegisterHotKey`; the
  platform-neutral parser is `HotKeyShortcutParser`.
- `WindowsAudioService` uses Core Audio COM for the current default render
  endpoint and registers an endpoint-volume callback.
- `WindowsBrightnessService` uses `EnumDisplayMonitors` and DXVA2 physical
  monitor APIs. It controls the first enumerated DDC/CI-capable monitor.
- Windows Forms `Screen` provides monitor/work-area data; `SystemEvents`
  reports display and time changes; `NotifyIcon` supplies the tray menu and
  outbound balloon notifications.
- Pinned `.exe` files are started without shell execution; `.lnk` files use
  ShellExecute. Paths are revalidated at pin and launch time.

### UI and background work

- `MainWindow` and `IslandViewModel` provide the Island, using a
  minute-aligned timer only while visible and time/status events.
- `DockWindow` has a 500 ms auto-hide timer only while the dock is waiting to
  hide. Its display-change listener is activated only while enabled.
- `WidgetWindow` is one time/power card. Its minute timer and status/display
  listeners are enabled only while the window is enabled.
- `ControlCenterWindow` owns its audio and brightness services through
  `ControlCenterViewModel`; closing it unsubscribes events and disposes native
  resources.
- `NotificationWindow` subscribes to the in-memory service only while open.
  Queued UI callbacks check closed/disposed state before touching controls.

## 3. Feature status matrix

| Feature | Implemented in source | Automated tests passed | Windows runtime verified | Not implemented / remaining |
|---|---|---|---|---|
| Core state/settings | Yes | Yes: settings, status and helpers | No Windows behavior required; app integration unverified | Schema migration, structured logging |
| Single-instance guard | Yes: SID-qualified named mutex | Yes: Core mutex tests | No | Real second-process Windows behavior |
| Dynamic Island | Yes: position, scale, expand, clock, power, preview | Core state/placement covered | No | Windows rendering, activation, taskbar and DPI checks |
| Control Center | Yes: settings, power, volume/brightness controls | No WPF/hardware tests | No | Windows hardware/layout verification; no dedicated panel expand/collapse |
| Wi-Fi/Bluetooth | Buttons open Windows Settings URIs | No | No | Direct state query or radio toggle |
| Audio | Default render endpoint via COM | No | No | Endpoint-change rebinding while panel stays open |
| Brightness | First DDC/CI-capable physical monitor | No | No | Internal laptop brightness and selecting among multiple supported displays |
| Battery/power | Win32 status and power messages | Core input validation only | No | Actual device, sleep/resume, and desktop behavior |
| Dock | Position, monitor choice, auto-hide, pins and launch | Geometry/path helper tests | No | Running-app indicators, icon extraction, real edge/DPI/taskbar behavior |
| Notifications | Bounded in-memory Orbit notifications; list, dismiss, clear, close | Core service behavior tested | No | Cross-app Windows notification ingestion and persistence across restarts |
| Widgets | One time/power card with monitor selection | Geometry helper tested | No | Multiple/customizable widget system |
| Themes | Shared dark/light dynamic resources | No visual tests | No | Windows appearance/accessibility verification |
| Startup | Per-user Run key command management | Command formatting tested | No | Registry, sign-in and failure/rollback runtime tests |
| Hotkey | Parser and `RegisterHotKey` registration/replacement | Parser tested | No | Real conflict/replacement/cleanup behavior |
| Preview package workflow | Configured: Windows x64 self-contained single-file publish and artifact upload | Automated tests run in workflow | No app runtime verification | Verify workflow artifact and test on Windows 10/11 |
| Installer/release | No | No | No | Installer, uninstaller, signing, update and release process |

## 4. Audit findings and changes

### Fixed in this audit

1. **Settings read could confuse a filesystem error with first run.** The
   previous `File.Exists` check can return `false` for inaccessible or invalid
   paths, which made `Load` return default settings instead of surfacing the
   read error. `JsonSettingsStore.Load` now treats only
   `FileNotFoundException` and `DirectoryNotFoundException` as first-run
   absence; other failures propagate. A regression test points the store at an
   existing directory and verifies that it does not return defaults.
2. **Failed settings replacement could leave a temporary file.** A write or
   replacement failure after the temporary file was created left a stale
   sibling file. `Save` now removes it on I/O/authorization failure and reports
   both the save and cleanup errors if cleanup also fails. A regression test
   forces replacement to fail and checks that no temporary file remains.
3. **Extended window styles were not explicitly committed.** Microsoft
   documents that some `SetWindowLongPtr` changes remain cached until
   `SetWindowPos` is called. `OrbitWindowBehavior.Attach` now calls
   `SetWindowPos` with `SWP_FRAMECHANGED` and no-move/no-size/no-z-order/
   no-activate flags. This correction compiles but still requires Windows
   runtime testing.

### Packaging follow-up

- `WindowsStartupManager` now resolves the app assembly in the
  framework-dependent `dotnet` launch case using `AppContext.BaseDirectory`.
  This avoids the IL3000 warning from `Assembly.Location` in single-file
  publishing.
- A Linux cross-publish produced
  `src/Orbit.App/bin/Release/net10.0-windows/win-x64/publish/Orbit.App.exe`:
  self-contained, single-file, PE32+ x86-64, 173,138,540 bytes (165.12 MiB).
  Optional PDB files were also present; no DLL or JSON runtime sidecars were
  present. The executable was not run on Windows.
- `.github/workflows/windows-x64.yml` runs tests and publishes the same target
  on a Windows runner, then uploads an `Orbit-Desktop-win-x64` artifact for 30
  days. The first GitHub Actions run (#46034975318) succeeded: 45 tests passed,
  the Windows runner produced a 173,139,056-byte `Orbit.App.exe`, and uploaded
  a 71,270,634-byte artifact. The app was not launched. The workflow uses
  current action majors (`checkout@v7`, `setup-dotnet@v6`,
  `upload-artifact@v7`) to avoid the Node 20 deprecation warning seen on that
  first run. The updated configuration also succeeded in run #46035337962:
  45 tests passed and the 71,270,672-byte artifact was uploaded. The app was
  not launched, so this is not Windows 10/11 runtime verification.

### Reviewed; known limitations rather than defects

- Single-instance mutex ownership is acquired and released on the WPF startup/
  shutdown thread. The automated test moves the second contender to another
  thread because mutex ownership is re-entrant on the same thread.
- Audio COM objects and callback registration are released by the owning
  Control Center view model. COM endpoint switching is not subscribed, and
  hardware/runtime cleanup remains unverified.
- DXVA2 physical-monitor handles are destroyed on disposal; failed destruction
  is reported and the service retains handles so another `Dispose` attempt is
  possible while the instance remains alive.
- Window event subscriptions and timers are removed on disable/close.
  Dispatcher callbacks queued before closure are guarded against reactivation.
- Startup/registry, P/Invoke, COM, notification-area, and WPF failures cannot be
  comprehensively exercised by the Linux test suite. Their source-level error
  paths are not evidence of runtime correctness.

No additional source defect was established with enough evidence to justify a
change in this audit. The unresolved items below are explicitly not claims of
working Windows behavior.

## 5. Security and reliability observations

- Application launching is limited to existing fully-qualified `.exe` and
  `.lnk` paths. `.exe` launches avoid ShellExecute; `.lnk` intentionally uses
  the Windows shell. Publisher/signature trust is not checked.
- Startup changes are scoped to HKCU; no machine-wide registry changes occur.
- Settings are local JSON. The app does not store credentials or call cloud
  APIs.
- No third-party Windows notification listener or package capability is
  implemented. The tray balloon is outbound and is not an OS notification
  ingestion path.
- The NuGet advisory scan reported no vulnerable packages from the configured
  source. This does not cover native Windows APIs, transitive components
  outside that source's advisory data, or constitute a security certification.
- Event subscribers run synchronously in Core service events. Exceptions from
  subscribers can propagate to the caller; current app consumers are limited,
  but this behavior should be considered when adding subscribers.
- No performance measurements or performance claims were made.

## 6. Build, automated tests and package scan

**Environment:** Ubuntu 24.04, .NET SDK 10.0.403. The following cross-build
and test commands were run after the audit code corrections:

```sh
dotnet build Orbit.Desktop.slnx -p:EnableWindowsTargeting=true
```

**Result:** succeeded; 0 warnings, 0 errors. `Orbit.App` compiled for
`net10.0-windows`. This did not launch WPF.

```sh
dotnet test Orbit.Desktop.slnx -p:EnableWindowsTargeting=true --no-build
```

**Result:** 45 passed, 0 failed, 0 skipped. The new tests cover the settings
read-error and failed-replacement cleanup regressions. All tests are xUnit
tests in `Orbit.Core.Tests`; no test executes WPF or Windows-only APIs.

```sh
EnableWindowsTargeting=true dotnet list Orbit.Desktop.slnx package --vulnerable --include-transitive
```

**Result:** no vulnerable packages reported for `Orbit.App`, `Orbit.Core`, or
`Orbit.Core.Tests` using the configured NuGet source.

```sh
git diff --check
```

**Result:** passed with no whitespace errors.

## 7. Windows 10/11 runtime test checklist

Run the applicable tests on **both Windows 10 and Windows 11**. Record Windows
build, hardware, monitor topology, DPI scaling, test steps and actual result.
Do not mark an item passed merely because the project cross-builds.

1. **Build and launch:** run `dotnet build Orbit.Desktop.slnx`,
   `dotnet test Orbit.Desktop.slnx`, then `dotnet run --project
   src/Orbit.App/Orbit.App.csproj`. Verify startup errors are visible rather
   than silent.
2. **Single instance:** launch two processes as the same user; verify the
   second exits and no duplicate tray/window/hotkey appears. Exit the first,
   launch again, and verify mutex reacquisition. Also test recovery after
   terminating the first process.
3. **Window lifecycle:** Alt+F4 the Island and verify hide behavior; explicitly
   exit from tray and Control Center; relaunch. Exit while all auxiliary
   windows are open and inspect for duplicate tray icons or hotkeys.
4. **Multi-monitor geometry:** test a single display; two displays with the
   secondary left/right/above/below the primary; negative coordinates; primary
   display changes; connect/disconnect; resolution and orientation changes.
   Verify Island, Dock, Widget and panels remain inside the intended work area.
5. **Mixed DPI:** test 100%, 125%, 150% and 200% scaling, including different
   scale factors per display. Move Orbit surfaces across displays and verify
   size/position remain sensible. Check taskbar overlap and Dock edge reveal.
6. **Native window styles:** verify the Island does not activate or steal
   focus, remains topmost only when enabled, is absent from Alt+Tab/taskbar as
   intended, and that `WS_EX_TOOLWINDOW`/`WS_EX_NOACTIVATE` take effect after
   `SetWindowPos(SWP_FRAMECHANGED)`.
7. **Dock:** test bottom/left/right, chosen monitor, auto-hide on/off, pointer
   reveal and hide delay, zero/one/many pins, reorder/remove, launch `.exe` and
   `.lnk`, deleted targets, and recovery when the configured monitor is
   disconnected. Confirm it does not permanently cover the Windows taskbar.
8. **Widget:** verify the single time/power card on selected displays. Toggle
   off/on repeatedly and verify its minute timer and status/display
   subscriptions stop and resume. Test a desktop without a battery and a
   battery device.
9. **Audio/COM:** set volume from Orbit and Windows, observe callback
   synchronization, change the default output device, unplug/replug an
   endpoint, then close the panel during/after changes. Verify unavailable
   endpoint messages and that closing releases the callback. Document whether
   reopening is required after endpoint changes.
10. **Brightness/DXVA2:** test at least one DDC/CI-capable external monitor and
    one unsupported display. Verify unavailable state is clear, adjust minimum
    and maximum, reconnect a monitor, and close the Control Center during
    updates. Do not infer laptop internal-panel support.
11. **Hotkey:** test default, valid replacement, malformed shortcut, a chord
    already owned by another app, failed replacement with the previous chord
    active, repeated conflict, and exit cleanup. Confirm whichever IDs remain
    registered are handled and unregistered.
12. **Startup/registry:** enable/disable startup and inspect only
    `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\OrbitDesktop`. Verify
    command quoting for development/framework-dependent and published
    executable launches, sign-in behavior, stale-command correction, and
    permission/write failure rollback.
13. **Notifications:** publish Orbit-generated previews; test enabled/disabled,
    category/time, newest-first cap, per-item dismiss, Clear, Close, Escape,
    empty state, tray balloon and changes during close. Restart and confirm
    history is not persisted. Confirm no third-party notification capture is
    claimed.
14. **Settings/recovery/themes:** verify settings persist across restart and
    components disable independently. Test dark/light resources on every
    window. With a disposable profile, test missing file, malformed JSON,
    unsupported values, inaccessible path, consent/no-consent recovery,
    backup preservation, failed save cleanup and rollback behavior.
15. **Power:** on battery hardware, compare percentage/charging state before
    and after AC unplug/reconnect and sleep/resume. On a desktop, verify battery
    information remains unavailable rather than fabricated.
16. **Native Settings links:** verify Wi-Fi, Bluetooth, display and sound
    buttons open their expected Windows Settings pages; confirm the UI does
    not imply Orbit directly reads or toggles Wi-Fi/Bluetooth.
17. **Failure/restart cleanup:** force-close and normal-exit the app with audio
    and DDC/CI active. Restart and check for released COM callbacks, physical
    monitor handles, event handlers, tray icon, mutex and hotkeys.

## 8. Performance and release readiness

**Not measured:** idle/active RAM and CPU, startup time, battery impact, and
animation cost. Existing event-driven updates and bounded timers reduce
unnecessary background work in source, but are not measurements.

Release readiness is **incomplete**: a Windows x64 build/test/artifact workflow
is configured, but there is no installer/uninstaller, signing, updater, schema
migration policy, performance baseline, or Windows runtime sign-off. The
workflow does not launch the app and cannot establish Windows runtime
compatibility.

## 9. Git status

This audit report and associated corrections accompany the pushed `main`
branch state. At completion, the worktree should be clean and `main` should
match `origin/main`; use `git status --short --branch` and `git log -1` for
the exact state. No release was published.
