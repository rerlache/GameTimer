# GameTimer

[![Publish GameTimer](https://github.com/rerlache/GameTimer/actions/workflows/publish.yml/badge.svg?branch=main)](https://github.com/rerlache/GameTimer/actions/workflows/publish.yml)

GameTimer is a Windows WPF desktop utility that selects a game process, counts down to a configured end time, warns before the deadline, and closes the game.

## Requirements

- Windows 10 or Windows 11
- Windows x64
- .NET 10 Desktop Runtime for framework-dependent builds

## Open the solution

Open `GameTimer.sln` in Visual Studio or Visual Studio Code.

## Build

```powershell
dotnet build .\GameTimer.sln -c Release
```

## Run

```powershell
dotnet run --project .\GameTimer.csproj
```

## Publish locally

The default distribution is a framework-dependent, win-x64, single-file executable. It requires the matching .NET 10 Desktop Runtime:

```powershell
dotnet publish .\GameTimer.csproj `
  -c Release `
  -r win-x64 `
  --self-contained false `
  -p:PublishSingleFile=true `
  -p:PublishReadyToRun=false `
  -p:PublishTrimmed=false `
  -o .\Publish
```

The publish output is created in `Publish\`.

## GitHub Actions builds

The `Publish GameTimer` workflow builds and publishes the application when:

- Project files, source files, XAML files, solution/project configuration, application icons, or the workflow itself change on `main`.
- The workflow is started manually from the GitHub Actions page.

A README-only or documentation-only push does not trigger the workflow.

The workflow runs on `windows-latest`, installs the .NET 10 SDK, builds `GameTimer.sln`, and publishes `GameTimer.csproj` for `win-x64` as framework-dependent and single-file.

Each run uploads the publish output directly as a GitHub Actions artifact named `GameTimer-win-x64-{run_number}`. GitHub wraps the artifact in an outer ZIP when downloaded; the ZIP contains the executable and publish files directly, with no second ZIP inside.

To download a build:

1. Open the repository in GitHub.
2. Select **Actions**.
3. Open **Publish GameTimer**.
4. Select a successful run.
5. Download **GameTimer-win-x64-{run_number}** from the Artifacts section.

GitHub Actions artifacts are build downloads, not GitHub Releases.

## Downloaded executable

The ZIP contains the published application files for Windows x64 directly, including `GameTimer.exe`. There is no additional ZIP inside it.

The executable is not code-signed, so Windows SmartScreen or antivirus software may show an additional warning the first time it runs.

Install the .NET 10 Desktop Runtime before starting the framework-dependent executable.

## Application icons

- `AppIcon.ico` is used for executable and Windows-native icon metadata.
- `AppIcon.png` is embedded and used by the WPF window, taskbar, and Alt+Tab surfaces.
- `AppIcon_org.png` is retained only as backup artwork and is excluded from build and publish output.
