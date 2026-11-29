# Verification

Date: 2026-11-29. Build host: CachyOS Linux (x86_64), kernel
`7.3.5-2-cachyos`. Repository: `/home/deus/Projects/gamepad-overlay`.

This file records only what was actually executed on this machine. No Windows
runtime, Windows CI run, controller hardware or Wine/Proton test is claimed.

## Toolchain installed

No .NET SDK was present initially (`dotnet: command not found`, no
`dotnet-sdk` package installed, no passwordless sudo). The official install
script was used without root:

```bash
curl -sSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
bash /tmp/dotnet-install.sh --channel 10.0 --install-dir "$HOME/.dotnet"
export PATH="$HOME/.dotnet:$PATH"
```

Results:

```
$ dotnet --list-sdks
10.0.404 [/home/deus/.dotnet/sdk]

$ dotnet --list-runtimes
Microsoft.AspNetCore.App 10.0.15 [/home/deus/.dotnet/shared/Microsoft.AspNetCore.App]
Microsoft.NETCore.App 10.0.15 [/home/deus/.dotnet/shared/Microsoft.NETCore.App]
```

Windows cross-targeting packs restored from NuGet for the app:

- `Microsoft.WindowsDesktop.App.Ref` 10.0.15
- `Microsoft.NetCore.App.Runtime.win-x64` 10.0.15
- `Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.15

`EnableWindowsTargeting=true` is set in
`src/GamepadOverlay.App/GamepadOverlay.App.csproj`.

## Commands and results

All commands were run from `/home/deus/Projects/gamepad-overlay` with
`$HOME/.dotnet` on `PATH`.

### Restore

```bash
dotnet restore GamepadOverlay.slnx
```

Result: success. Last run restored Core and App (133 ms for App) and reported
one project up to date. The initial run restored all three projects and
downloaded the Windows Desktop targeting/runtime packs.

### Build (Windows-targeted projects on Linux)

```bash
dotnet build GamepadOverlay.slnx -c Release --no-restore
```

Result:

```
GamepadOverlay.Core -> .../src/GamepadOverlay.Core/bin/Release/net10.0/GamepadOverlay.Core.dll
GamepadOverlay.Tests -> .../src/GamepadOverlay.Tests/bin/Release/net10.0/GamepadOverlay.Tests.dll
GamepadOverlay.App -> .../src/GamepadOverlay.App/bin/Release/net10.0-windows/GamepadOverlay.dll

Build succeeded.
    0 Warning(s)
    0 Error(s)
```

This compiled the WPF XAML, WinForms tray code, XInput P/Invoke, hotkey code and
both project types on Linux. It is a cross-build, not a Windows run.

One initial build failure was fixed during development: `net10.0-windows` has
TargetPlatformVersion 7.0 by default, so `SupportedOSPlatformVersion=10.0.17763.0`
was invalid (NETSDK1135). The property was removed; Windows 10/11 support is
declared in `app.manifest`. The final build above is clean.

### Tests

```bash
dotnet test src/GamepadOverlay.Tests/GamepadOverlay.Tests.csproj \
  -c Release --no-build
```

Result (final run):

```
Passed!  - Failed: 0, Passed: 56, Skipped: 0, Total: 56, Duration: 57 ms
```

Coverage by test class:

- `NormalizationTests` (15): trigger 0/128/255 → 0/50.2/100, full trigger
  range, stick min/max/center, percent and steering clamping, NaN/infinity.
- `SteeringProcessorTests` (8): deadzone boundary, signed output, center
  hysteresis, disabled deadzone, full scale, deadzone clamping, reset.
- `FormattingTests` (14): `← 42%`, `0%`, `42% →`, rounding, clamping,
  out-of-range values.
- `ControllerTrackerTests` (8): lowest-index auto selection, no controllers,
  explicit selection, explicit disconnect/reconnect, auto switch on disconnect,
  failed read, invalid preferred index.
- `OverlayModelTests` (6): LT→throttle, RT→brake, steering sign, disconnect
  zeroing, hysteresis reset on disconnect, configurable deadzone.
- `SettingsTests` (5): defaults, normalization/clamping, hotkey repair, clone
  independence, JSON round-trip (including omission of the computed `IsValid`
  property).

These tests ran on Linux against the platform-independent `GamepadOverlay.Core`
project. They do not test WPF, XInput, the tray, or Windows APIs.

### Publish

```bash
dotnet publish src/GamepadOverlay.App/GamepadOverlay.App.csproj \
  -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:DebugType=None -p:DebugSymbols=false \
  -p:EnableWindowsTargeting=true \
  -o dist/GamepadOverlay-win-x64
```

Result: success. The publish folder contained exactly one executable before the
README was copied for the portable ZIP:

```
dist/GamepadOverlay-win-x64/GamepadOverlay.exe   173,147,831 bytes
```

SHA-256:

```
4022daf7133a5f829f4e91ef14169b18c72d19bb32c1965833ac531f999beab7  GamepadOverlay.exe
```

MSBuild properties used for that publish:

```
OutputType                        WinExe
TargetFramework                   net10.0-windows
RuntimeIdentifier                 win-x64
SelfContained                     true
PublishSingleFile                 true
IncludeNativeLibrariesForSelfExtract true
PlatformTarget                    x64
EnableWindowsTargeting            true
```

The output was checked as a PE image:

```
$ file dist/GamepadOverlay-win-x64/GamepadOverlay.exe
PE32+ executable (GUI) x86-64, for MS Windows

$ objdump -p ... | grep Subsystem
Subsystem  00000002 (Windows GUI)
```

So the output is a 64-bit Windows GUI executable, not a console executable.
That is the extent of what the PE inspection proves.

### Portable ZIP

The Linux host has no `zip` binary, so the ZIP was created with Python's
standard `zipfile` module:

```bash
cp README.md dist/GamepadOverlay-win-x64/
(cd dist/GamepadOverlay-win-x64 && \
  python3 -m zipfile -c ../GamepadOverlay-win-x64.zip GamepadOverlay.exe README.md)
```

Result:

```
dist/GamepadOverlay-win-x64.zip   71,578,455 bytes

SHA-256:
fcff3a2a4ca6b561770d73283728d52cd4dea7234f9bd7911b277a3d39489761  GamepadOverlay-win-x64.zip
```

The archive contains `GamepadOverlay.exe` and `README.md`. CI creates the same
ZIP with `Compress-Archive` (Windows PowerShell).

## What was not verified (and why)

1. **Windows runtime execution.** The exe was not run at all. This is an Arch
   Linux host with no Windows installation, and the task explicitly forbids
   testing under Wine/Proton.
2. **Overlay rendering, transitions, tray icon, hotkey registration,
   click-through, dragging, DPI behavior, multi-monitor clamping and settings
   window interactions.** These need Windows. The WPF code compiled and the
   logic is reviewed, but no screenshot or runtime observation exists.
3. **XInput behavior and controller compatibility.** No physical controller was
   present. The Flydigi Vader 4 Pro was not connected. `XInputGetState`
   P/Invoke, the `xinput1_4.dll` → `xinput1_3.dll` fallback and the gamepad
   struct layout compile but were not exercised on Windows.
4. **Single-file self-extraction.** WPF self-contained single-file publishing
   and `IncludeNativeLibrariesForSelfExtract` produced one exe on Linux, but the
   bundle was not started on Windows. A non-single-file self-contained fallback
   command is documented in `README.md`.
5. **GitHub Actions.** The workflow was not triggered: this repository has no
   GitHub remote, credentials or runner available here. `.github/workflows/build.yml`
   is unexecuted. The current workflow installs Inno Setup 6 with Chocolatey,
   locates `ISCC.exe`, fails the job if the installer cannot be built, uploads
   both artifacts, and has a separate `release` job that publishes a GitHub
   Release for `v*` tags. None of that has run. No CI result or release is
   claimed.
6. **Inno Setup installer.** `ISCC.exe` is Windows-only and was not available
   on this host, so `installer/GamepadOverlay.iss` was not compiled and
   `dist/GamepadOverlay-Setup.exe` was not produced or executed here. The
   script (per-user install, `x64compatible`, `MinVersion=10.0`, Start Menu and
   optional desktop shortcuts, uninstall entry, README alongside the exe) was
   reviewed by hand but not compiler-validated and not installed on Windows.
   The resulting Start Menu shortcut, Apps & features uninstall entry,
   `%LOCALAPPDATA%\Programs\GamepadOverlay` layout and SmartScreen behavior are
   unverified.
7. **Code signing / SmartScreen.** The build is unsigned; no signing was
   attempted.

## Manual verification required by the Windows recipient

Run the 18-item checklist in `README.md` on Windows 10/11 x64 with the actual
controller. At minimum: confirm launch, RT 0–100, LT 0–100, left-stick steering
both directions and center, windowed and borderless fullscreen, click-through,
the global hotkey while a game is focused, opacity/size/position, persistence
across restart, and disconnect/reconnect without a crash.

If the single-file exe fails to start (unverified), rebuild and use the
folder-based self-contained publish command in `README.md` to distinguish a
single-file bundling issue from an application issue.

No result in this document is fabricated or inferred from code alone; the
untested items above are explicitly marked as unverified.

## Appearance studio verification (Phase 4 polish)

Linux verification only:

```bash
dotnet build GamepadOverlay.slnx -c Release --no-restore
dotnet test src/GamepadOverlay.Tests/GamepadOverlay.Tests.csproj -c Release --no-build
```

- Build: success, 0 warnings, 0 errors. WPF XAML (settings studio, controls,
  preview surface) compiled with the Windows Desktop reference packs.
- Tests: 141 passed, 0 failed. These cover the platform-independent appearance
  model, explicit global-color inheritance flags, explicit label colors and
  global-label serialization, normalized profile serialization, shadow window
  margins, empty disconnected wording, layout metrics, profile rename/import/
  validation, settings migration and JSON round-trips.
- Phase 4/final changes covered by code/build: explicit `UseGlobal…` flags
  instead of alpha-0 inheritance, accent-colored steering center/marker pens,
  secondary-text global labels, explicit label colors with Match fill,
  1:1 scrollable preview, profile-selection clearing and custom-profile
  replacement confirmation (Save As and Import), color/font save validation
  with stale-error cleanup, smaller work-area-aware settings window, shadow
  margins in window metrics and layout tests, and empty disconnected wording.

**Not verified on this Linux host:** the appearance studio window layout,
live preview rendering (including centering/scrolling and the rendered-size
label), native color picker, installed-font enumeration and font validation,
file dialogs, profile-list confirmation/interactions, DPI behavior, real overlay
updates after Save, shadow rendering/clipping, and visual fidelity. The Windows
recipient must run the checklist in `README.md`, especially items 13–18:
1:1 preview size/scale, all five indicator styles, preset apply/save-as-custom,
profile replacement confirmation for Save As and Import, Use-global
inheritance, global label/Match fill, accent center/marker, color/font
validation, profile export/import, empty disconnected text, Cancel/Discard and
persistence across restart, while confirming controller, deadzone,
click-through, position and hotkey behavior are unchanged.
