# Building

GamepadOverlay is a .NET 10 application: a platform-independent core library, a WPF Windows app, and xUnit tests. This document covers building on Windows, cross-building on Linux, publishing the self-contained `win-x64` artifacts, and the GitHub Actions release pipeline.

- [Prerequisites](#prerequisites)
- [Build and test](#build-and-test)
- [Publish a self-contained build](#publish-a-self-contained-build)
- [Portable ZIP](#portable-zip)
- [Installer](#installer)
- [GitHub Actions](#github-actions)
- [Cross-building on Arch Linux](#cross-building-on-arch-linux)
- [Troubleshooting the build](#troubleshooting-the-build)

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). `global.json` pins `10.0.100` with `rollForward: latestFeature`, so a newer 10.0 feature band works.
- Windows 10/11 x64 to **run** the WPF app. Building the WPF project on Linux is supported through `EnableWindowsTargeting`, but the result cannot be executed there.
- [Inno Setup 6](https://jrsoftware.org/isinfo.php) only when compiling the installer.
- No administrator rights are required to build or run the app.

Verify the SDK:

```bash
dotnet --list-sdks
dotnet --info
```

## Build and test

From the repository root:

```bash
dotnet restore GamepadOverlay.slnx
dotnet build GamepadOverlay.slnx -c Release --no-restore
dotnet test src/GamepadOverlay.Tests/GamepadOverlay.Tests.csproj -c Release --no-build
```

The solution is `GamepadOverlay.slnx`, the .NET 10 SDK solution format. Visual Studio 2022 17.13+ and the .NET 10 CLI can open it.

Projects:

| Project | Target | Purpose |
| --- | --- | --- |
| `src/GamepadOverlay.Core` | `net10.0` | Input normalization, steering, model, settings, appearance, profiles; no Windows references |
| `src/GamepadOverlay.App` | `net10.0-windows` | WPF overlay, XInput provider, polling, tray, hotkey, settings UI |
| `src/GamepadOverlay.Tests` | `net10.0` | xUnit tests for the core |

`EnableWindowsTargeting=true` is set in `src/GamepadOverlay.App/GamepadOverlay.App.csproj`, which lets a Linux SDK restore the Windows Desktop reference/runtime packs from NuGet.

The tests cover the platform-independent core only. They do not exercise WPF, XInput, the tray, the hotkey, or Windows APIs. See [Verification](VERIFICATION.md) for what has actually been run.

## Publish a self-contained build

The distribution build is a self-contained, single-file Windows GUI executable. It bundles .NET, so the recipient needs no runtime installation.

```bash
dotnet publish src/GamepadOverlay.App/GamepadOverlay.App.csproj \
  -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:DebugType=None -p:DebugSymbols=false \
  -o dist/GamepadOverlay-win-x64
```

Result:

```text
dist/GamepadOverlay-win-x64/GamepadOverlay.exe
```

The app is a `WinExe` (`net10.0-windows`, `PlatformTarget=x64`), so the output is a GUI executable with no console window. The output is unsigned.

If a single-file bundle fails to start on a recipient machine, publish the same build as a folder to isolate bundling from application behavior:

```bash
dotnet publish src/GamepadOverlay.App/GamepadOverlay.App.csproj \
  -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=false \
  -p:DebugType=None -p:DebugSymbols=false \
  -o dist/GamepadOverlay-win-x64-folder
```

`dist/` is git-ignored; do not commit build output.

## Portable ZIP

The release ZIP contains `GamepadOverlay.exe` and `README.md`. On Windows PowerShell, matching CI:

```powershell
Copy-Item README.md dist/GamepadOverlay-win-x64/README.md -Force
Compress-Archive -Path dist/GamepadOverlay-win-x64/* `
  -DestinationPath dist/GamepadOverlay-win-x64.zip -Force
```

On a Linux host without `zip`, Python's standard library produces an equivalent archive:

```bash
cp README.md dist/GamepadOverlay-win-x64/
(cd dist/GamepadOverlay-win-x64 && \
  python3 -m zipfile -c ../GamepadOverlay-win-x64.zip GamepadOverlay.exe README.md)
```

## Installer

`installer/GamepadOverlay.iss` is an Inno Setup 6 script that packages `dist/GamepadOverlay-win-x64` plus `README.md`.

Properties that matter:

- Per-user install under `%LOCALAPPDATA%\Programs\GamepadOverlay`.
- `PrivilegesRequired=lowest`: no administrator prompt.
- `MinVersion=10.0` and `x64compatible`.
- Start Menu shortcut, optional desktop shortcut, uninstall entry, optional launch after install.
- Output: `dist/GamepadOverlay-Setup.exe`.

The version is passed by CI. `MyAppVersion` is the tag without the leading `v`; `MyAppVersionNumeric` must be up to four numeric components. Untagged builds use the app project's `<Version>` (currently `1.3.0`).

Build locally on Windows after publishing:

```powershell
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" `
  "/DMyAppVersion=1.3.0" `
  "/DMyAppVersionNumeric=1.3.0.0" `
  "installer\GamepadOverlay.iss"
```

The script writes `dist\GamepadOverlay-Setup.exe`. CI locates `ISCC.exe` with `Get-Command` and the standard install paths, and fails the job if compilation fails or the output is missing.

## GitHub Actions

Workflow: [`.github/workflows/build.yml`](../.github/workflows/build.yml), job `windows` on `windows-latest`.

Triggers:

- Push to `main` or `dev`
- Pull requests
- Tags matching `v*`
- Manual dispatch

Steps:

1. Checkout and install the latest .NET 10 SDK (`10.0.x`).
2. `dotnet restore GamepadOverlay.slnx`.
3. `dotnet build GamepadOverlay.slnx -c Release --no-restore`.
4. `dotnet test` the core test project with TRX output.
5. Publish the self-contained `win-x64` single-file build to `dist/GamepadOverlay-win-x64`.
6. Copy `README.md` and create `dist/GamepadOverlay-win-x64.zip` with `Compress-Archive`.
7. Install Inno Setup 6 with Chocolatey and compile `installer/GamepadOverlay.iss` to `dist/GamepadOverlay-Setup.exe`.
8. Upload the portable ZIP, installer, and test results as workflow artifacts.

A separate `release` job runs only for `refs/tags/v*`. It downloads the artifact and publishes a GitHub Release with generated release notes, attaching both files. No manual upload is needed.

To release:

```bash
git tag v1.2.1
git push origin v1.2.1
```

The tag must match `v*`. The installer version is derived from it; keep the assembly `<Version>` in `src/GamepadOverlay.App/GamepadOverlay.App.csproj` in sync when preparing a release.

## Cross-building on Arch Linux

The reference build used a user-local .NET 10 SDK without root:

```bash
curl -sSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
bash /tmp/dotnet-install.sh --channel 10.0 --install-dir "$HOME/.dotnet"
export PATH="$HOME/.dotnet:$PATH"
dotnet --list-sdks
```

With root access on Arch/CachyOS, `sudo pacman -S dotnet-sdk` (or `dotnet-sdk-bin`) is an alternative.

The same restore, build, test, and publish commands work from the repository root. The Windows Desktop targeting and runtime packs are restored from NuGet because of `EnableWindowsTargeting`. This compiles WPF XAML, WinForms tray code, P/Invoke, and the hotkey code, but it is a cross-build: it cannot run the app or verify overlay behavior. WPF publishes a PE32+ Windows GUI image that can be inspected with `file` or `objdump` but not executed on Linux.

On Linux, use the Python ZIP command above if the `zip` utility is unavailable.

## Troubleshooting the build

- **`NETSDK1100` / Windows targeting error on Linux** — confirm `EnableWindowsTargeting=true` is present in the app project and rerun restore.
- **SDK not selected** — `global.json` requires a 10.0 SDK with `latestFeature` roll-forward. Run `dotnet --list-sdks` with the intended SDK first on `PATH`.
- **Windows Desktop packs missing** — run `dotnet restore GamepadOverlay.slnx` without `--no-restore`; the first cross-build downloads the reference and runtime packs.
- **Installer fails in CI** — the job fails deliberately if `ISCC.exe` is missing or compilation fails. Check the `Build installer` step log for the Inno Setup error.
- **Single-file executable does not start on Windows** — publish the folder fallback above to determine whether the issue is bundling or the app. See [Troubleshooting](TROUBLESHOOTING.md#startup-and-launch).
