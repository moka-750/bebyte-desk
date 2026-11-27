# Orbit Desktop

Orbit Desktop is an offline-first WPF enhancement layer for Windows 10 and 11.
It coexists with Explorer and does not replace or modify the Windows shell.
The app is implemented in C# on .NET 10.

## What is implemented

- **Dynamic Island:** a borderless Island window with time, power state, and
  Orbit-generated notification previews.
- **Control Center:** local settings, battery information, master output volume
  through Windows Core Audio, and DDC/CI brightness when a connected monitor
  supports it. Wi-Fi and Bluetooth actions open native Windows Settings pages;
  they do not directly read or change radio state.
- **Notifications:** a bounded, in-memory list of Orbit-generated notifications
  with timestamps, categories, per-item dismissal, Clear, Close, and Escape.
  History is not saved across app restarts. Notifications from other Windows
  apps are not captured.
- **Dock:** configurable bottom/left/right placement, monitor selection,
  auto-hide, and pinned `.exe`/`.lnk` launching. Running-app indicators and
  icon extraction are not implemented.
- **Widgets:** one time-and-power status card on a selected monitor. This is
  not a multi-widget or user-extensible widget system.
- **Windows integration:** per-user startup registration, a notification-area
  icon, event-driven battery status, and a configurable Control Center hotkey.

These features are **implemented in source**, but Windows runtime behavior has
not yet been verified. See [DEEP_AUDIT.md](./DEEP_AUDIT.md) for precise
implementation status, automated validation, limitations, and the Windows
test checklist.

## Build and tests

Requires the .NET 10 SDK. On Linux, cross-build the Windows-targeted WPF app:

```sh
dotnet build Orbit.Desktop.slnx -p:EnableWindowsTargeting=true
```

Run the automated Core/helper tests:

```sh
dotnet test Orbit.Desktop.slnx -p:EnableWindowsTargeting=true
```

A Linux cross-build and the automated Core tests do not launch WPF or verify
Windows APIs. The app still needs the Windows 10/11 runtime and hardware tests
listed in [DEEP_AUDIT.md](./DEEP_AUDIT.md).

## Download a Windows preview

The [Windows x64 Preview workflow](https://github.com/moka-750/bebyte-desk/actions/workflows/windows-x64.yml)
runs on pushes to `main` and can also be started manually. A successful run
publishes a Release, `win-x64`, self-contained single-file build and uploads
the `Orbit-Desktop-win-x64` artifact for 30 days. Open a successful workflow
run, download the artifact, extract it, and launch `Orbit.App.exe`.

The executable bundles the .NET runtime, so installing .NET separately is not
required. The artifact is unsigned and is not a public GitHub Release. The
workflow builds and tests the project but does not launch Orbit; Windows 10/11
runtime behavior remains unverified until tested on those systems.

For project history and next-step handover, see
[PROJECT_HANDOVER.md](./PROJECT_HANDOVER.md) and
[PROJECT_CONTEXT.md](./PROJECT_CONTEXT.md). Follow [AGENTS.md](./AGENTS.md)
for development rules.
