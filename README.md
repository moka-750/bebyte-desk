# Orbit Desktop

Orbit Desktop is an offline-first WPF enhancement layer for Windows 10 and 11.
It is designed to coexist with Explorer and never replaces or modifies the
Windows shell.

The current implementation includes a configurable Dynamic Island, a Control
Center, local notification history, a configurable Dock and Widgets window, local JSON settings, Windows battery/power status events, per-user
startup registration, a notification-area exit path, system master-volume
control, and DDC/CI monitor brightness when the display supports it. Wi-Fi and
Bluetooth buttons open the corresponding native Windows Settings pages.
Incoming notifications from other apps are not captured; current notification
support is for Orbit-generated and explicitly published Orbit previews only.

## Build and test

Requires the .NET 10 SDK. On Linux, cross-build the Windows-targeted WPF app
with:

```sh
dotnet build Orbit.Desktop.slnx -p:EnableWindowsTargeting=true
```

Run Core tests with:

```sh
dotnet test Orbit.Desktop.slnx -p:EnableWindowsTargeting=true
```

A Linux cross-build does not run or visually verify WPF or Windows API
integrations. Run the app and validate native behavior on Windows.

See [PROJECT_CONTEXT.md](./PROJECT_CONTEXT.md) for the architecture, current
implementation status, known limitations, validation results, and handover
steps. Follow [AGENTS.md](./AGENTS.md) for development rules.
