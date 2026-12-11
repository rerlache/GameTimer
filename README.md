# GameTimer

[![Publish GameTimer](https://github.com/rerlache/GameTimer/actions/workflows/publish.yml/badge.svg?branch=main)](https://github.com/rerlache/GameTimer/actions/workflows/publish.yml)
[![Latest Release](https://img.shields.io/github/v/release/rerlache/GameTimer?label=latest%20release)](https://github.com/rerlache/GameTimer/releases/latest)

**GameTimer** is a Windows desktop utility that starts a countdown for a selected game, warns you before the deadline, and closes the game when the session ends.

> **Current version:** `1.3.0`  
> **Latest build:** [Download the latest release](https://github.com/rerlache/GameTimer/releases/latest)

## Download

Download `GameTimer-win-x64-*.zip` from the [latest GitHub release](https://github.com/rerlache/GameTimer/releases/latest), extract it, and run `GameTimer.exe`.

No installer is required.

### Requirements

- Windows 10 or Windows 11
- Windows x64
- [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) for the distributed framework-dependent build

> The executable is not code-signed. Windows SmartScreen or an antivirus product may display a warning the first time it runs.

## Features

- **Manual process selection** — choose a running game from the process list.
- **Automatic game detection** — lock onto a likely running game automatically.
- **Five-minute countdown increments** — select an end time from the available options.
- **Configurable warnings** — receive a warning 5, 10, 15, 20, 30, 45, or 60 minutes before the deadline.
- **Final countdown** — repeated urgent warnings appear during the final five minutes.
- **Session protection** — the Stop Timer button is disabled after the configured warning time is reached.
- **System-tray operation** — starting the timer hides the main window from the taskbar and moves it to the system tray.
- **Always-visible timer window** — the main window remains on top while it is open.
- **Safe shutdown confirmation** — closing the app during an active timer requires confirmation and warns when it will close the selected game.
- **Two-stage process closing** — attempts a graceful game close at the end of the session, then uses a bounded fallback for processes that remain open.
- **Maximum session duration** — sessions can be configured for up to 10 hours.

## How It Works

1. Select a running game or use automatic detection.
2. Choose an end time and warning period.
3. Start the timer.
4. GameTimer minimizes to the system tray and continues counting down.
5. Receive an informational warning before the deadline and urgent warnings during the final five minutes.
6. When time expires, GameTimer attempts to close the selected game gracefully.

## System Tray

After a timer starts successfully:

- The main window is hidden.
- The application disappears from the taskbar.
- A GameTimer tray icon is created.
- Double-click the tray icon or select **Show GameTimer** to restore the window.
- Selecting **Exit** follows the normal close-confirmation flow while a timer is active.

## Development

### Prerequisites

- Windows 10 or Windows 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Visual Studio or VS Code

### Build

```powershell
dotnet build .\GameTimer.sln --configuration Release
```

### Run

```powershell
dotnet run --project .\GameTimer.csproj
```

### Publish locally

The following command creates a framework-dependent, Windows x64, single-file executable:

```powershell
dotnet publish .\GameTimer.csproj `
  --configuration Release `
  --runtime win-x64 `
  --self-contained false `
  -p:PublishSingleFile=true `
  -p:PublishTrimmed=false `
  -p:PublishReadyToRun=false `
  --output .\Publish
```

The publish output is written to `Publish\`.

## Project Structure

| Path | Purpose |
|---|---|
| `MainWindow.xaml` | Main application layout |
| `MainWindow.xaml.cs` | Timer, process detection, tray, warning, and shutdown behavior |
| `WarningWindow.xaml` | Warning and close-confirmation window layout |
| `WarningWindow.xaml.cs` | Informational warning and confirmation behavior |
| `GameTimer.csproj` | Project configuration and single-source application version |
| `AppIcon.ico` | Executable and Windows-native icon |
| `AppIcon.png` | WPF window, taskbar, and Alt+Tab icon |
| `.github/workflows/publish.yml` | Automated build, publish, artifact, and release workflow |

## Versioning

The project version is maintained in `GameTimer.csproj`:

```xml
<GameTimerVersion>1.3.0</GameTimerVersion>
```

GitHub Actions derives the release versions from this value:

- `AssemblyVersion`: `1.3.0.0`
- `FileVersion`: `1.3.0.<GitHub run number>`
- `InformationalVersion`: `1.3.0-build.<GitHub run number>`

Change only `<GameTimerVersion>` when preparing a new application release.

## Releases

The `Publish GameTimer` workflow runs when relevant source, project, icon, solution, or workflow files change on `main`. It can also be started manually.

Each successful workflow run:

1. Builds the project for `win-x64`.
2. Publishes a framework-dependent single-file executable.
3. Uploads a GitHub Actions artifact.
4. Creates or updates a GitHub Release.
5. Attaches a ZIP containing `GameTimer.exe` directly.
6. Deletes older matching GameTimer Actions artifacts.

Download completed builds from:

- [GitHub Releases](https://github.com/rerlache/GameTimer/releases)
- [GitHub Actions](https://github.com/rerlache/GameTimer/actions/workflows/publish.yml)

## Safety and Limitations

- GameTimer closes only process IDs associated with the selected or detected game.
- At the configured end time, the app attempts a graceful close before using fallback process termination.
- Closing the app during an active timer requires a Yes/No confirmation.
- Auto-detection may not identify every game; manual process selection is available as a fallback.
- The app is Windows-only.
- The distributed executable is framework-dependent and requires the .NET 10 Desktop Runtime.

## Contributing

Bug reports and feature requests can be submitted through [GitHub Issues](https://github.com/rerlache/GameTimer/issues).

## License

No license file is currently included in the repository. If you plan to distribute or reuse the project outside personal use, an explicit license should be added and documented here.
