# Orbit Desktop Development Rules

These rules apply to all contributors and AI assistants working in this
repository.

## Product and platform

- Build Orbit Desktop as an enhancement layer for Windows, not as a replacement
  for Explorer or the Windows shell.
- Never modify, replace, or delete Windows system shell files.
- Use C# and .NET 10. Use WPF for the Windows desktop UI and Windows APIs for
  native integration where needed.
- Do not use Electron or Chromium.
- Keep core functionality offline. Do not add paid APIs, API keys, mandatory
  cloud services, subscriptions, or unnecessary dependencies.
- SQLite is allowed only when persistent local storage is actually needed.
- Treat 4 GB RAM and older Intel Core i3 computers as target constraints, not a
  performance promise. Measure before making performance claims.

## Architecture and behavior

- Keep components independently configurable and disableable.
- Prefer event-driven updates over unnecessary polling. Any polling must have a
  demonstrated need and a bounded lifecycle.
- Keep platform-independent logic in Core; isolate Windows-specific behavior
  behind appropriate boundaries.
- Use supported Windows APIs for native controls. If a capability is
  unavailable on a device or requires a packaged-app permission model, show it
  as unavailable or link to Windows Settings; never simulate it or label a
  shortcut as a direct system control.
- Dispose native handles, event subscriptions, COM callbacks, and tray
  resources when their owning component closes.
- Preserve existing behavior unless a requested change explicitly alters it.
  Inspect callers and related files before changing or removing existing code.
- Use clear types, validation, and explicit error reporting. Avoid silent
  fallbacks and broad exception handling.
- Add tests for behavior introduced or fixed, preferably in an existing test
  project. Do not add tests that merely restate implementation details.

## Changes and dependencies

- Make precise, task-scoped changes. Do not reformat or refactor unrelated code.
- Follow existing naming, formatting, and localization patterns.
- Do not overwrite or discard user changes. Inspect `git status` and relevant
  files before edits.
- Do not install dependencies unless a manifest was changed or the selected
  validation command fails because a required tool/package is missing.
- Do not create commits, push, publish, or deploy unless explicitly authorized.

## Build, test, and platform honesty

- Run the smallest relevant build/test command after changes and report its
  actual result.
- On Linux, a Windows-targeted cross-build can be attempted with:

  ```sh
  dotnet build Orbit.Desktop.slnx -p:EnableWindowsTargeting=true
  ```

- A Linux cross-build does not execute WPF or verify its appearance, Windows
  APIs, installer behavior, or Windows runtime behavior. State clearly what
  still requires Windows verification.
- Test Windows-only integrations on Windows hardware/VMs, including absent
  hardware capabilities and cleanup paths. Do not treat compilation as proof
  that a P/Invoke or COM API works at runtime.
- Do not claim a feature is complete unless it is implemented and verified.
  Do not claim performance targets without measurements.

## Project handover

- Read `PROJECT_CONTEXT.md` before beginning work and keep it accurate.
- Update `PROJECT_CONTEXT.md` after each significant milestone with actual
  architecture/files, completed and incomplete work, known issues, exact
  build/test results, environment limitations, and specific next steps.
- Never assume that untracked project files are disposable. Do not repeat work
  already documented as completed unless a fresh check finds a regression.
