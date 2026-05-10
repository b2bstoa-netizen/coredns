# Core

Core is a Windows tray controller for the bundled DPI/DNS engine. It runs as a friendly background app, exposes Start/Stop controls from the tray, and lets users switch between saved DNS profiles without touching batch files.

## Download

For normal users, publish `dist/core_setup.exe` in GitHub Releases and tell them to run that installer.

## Features

- Tray app with a modern WinForms interface
- Start, Stop and Restart controls
- Saved DNS profile selection
- UAC prompt only when the engine needs admin rights
- Optional launch at Windows startup
- Self-contained setup executable
- Start Menu and optional Desktop shortcuts

## Build

Run PowerShell from the repository root:

```powershell
powershell -ExecutionPolicy Bypass -File .\build\build.ps1
```

Outputs:

- `core\` portable app folder
- `dist\core\` release copy of the portable app
- `dist\core_setup.exe` installer for GitHub Releases

## Repository Layout

```text
src/
  Core.App/      Tray UI application
  Core.Helper/   Elevated start/stop helper
  Core.Setup/    Self-contained installer
build/
  build.ps1      Release build script
assets/
  core-icon.*    Generated app and setup icon assets
docs/
  README-CORE.txt
core/            Portable build output
dist/            Release output
licenses/        Upstream license notices
x86/             Original bundled engine files
```

## License Notice

The bundled engine and WinDivert files are redistributed with their original license notices in `licenses/`. Keep those files with every release.
