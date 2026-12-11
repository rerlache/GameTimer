# GameTimer

[![Publish GameTimer](https://github.com/rerlache/GameTimer/actions/workflows/publish.yml/badge.svg?branch=main)](https://github.com/rerlache/GameTimer/actions/workflows/publish.yml)

**Current project version:** maintained in `GameTimer.csproj`  
**Latest release:** [Download the latest GameTimer build](https://github.com/rerlache/GameTimer/releases/latest)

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

## GitHub Actions builds and releases

The `Publish GameTimer` workflow builds and publishes the application when:

- Relevant project, source, XAML, icon, solution, or workflow files change on `main`.
- The workflow is started manually from the GitHub Actions page.

A README-only or documentation-only push does not trigger the workflow.

The workflow runs on `windows-latest`, reads the project base version from `GameTimer.csproj`, and combines it with GitHub's `run_number` to create a build identity such as `{project_version}-build.{run_number}`. Git tags are not used as application versions.

Each successful run:

- Publishes the framework-dependent, win-x64, single-file application.
- Uploads an Actions artifact named `GameTimer-win-x64-{project_version}-build.{run_number}`.
- Creates `GameTimer-win-x64-{project_version}-build.{run_number}.zip` as the release asset.
- Creates or updates a GitHub Release named `GameTimer {project_version} — Build {run_number}`.
- Deletes older matching Actions artifacts after the release succeeds.

GitHub Actions artifacts and GitHub Releases are both downloadable. The Release contains a ZIP with the executable and published support files directly; it does not contain a second nested project ZIP.

To download a build:

1. Open the repository in GitHub.
2. Select **Actions**.
3. Open **Publish GameTimer**.
4. Select a successful run.
5. Download the matching `GameTimer-win-x64-{project_version}-build.{run_number}` artifact.

To download the latest published release:

- Open [the latest GameTimer release](https://github.com/rerlache/GameTimer/releases/latest).

## Downloaded executable

The ZIP contains the published application files for Windows x64 directly, including `GameTimer.exe`. There is no additional ZIP inside it.

The executable is not code-signed, so Windows SmartScreen or antivirus software may show an additional warning the first time it runs.

Install the .NET 10 Desktop Runtime before starting the framework-dependent executable.

## Application icons

- `AppIcon.ico` is used for executable and Windows-native icon metadata.
- `AppIcon.png` is embedded and used by the WPF window, taskbar, and Alt+Tab surfaces.
- `AppIcon_org.png` is retained only as backup artwork and is excluded from build and publish output.
