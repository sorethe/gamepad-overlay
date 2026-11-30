# Verification

Status: Linux build and test verification for **v1.2.0** (commit `240ea75`). Interactive Windows runtime verification is still outstanding. This document records only what was actually executed on the Linux build host, plus repository status that is independently visible on GitHub. It does not claim a Windows run, controller hardware test, or screenshot.

At the time of this documentation pass, the GitHub repository reports a green Windows CI workflow and green Inno Setup release pipeline for v1.2.0. Those runs were not executed on this host and are not re-verified here.

- Environment: CachyOS Linux (x86_64), kernel `7.3.5-2-cachyos`, repository `/home/deus/Projects/gamepad-overlay`.
- Runtime under test: none. The published Windows executable cannot run on this host.
- Hardware under test: none. No controller was connected.

## Toolchain

No .NET SDK was present initially (`dotnet: command not found`, no `dotnet-sdk` package installed, no passwordless sudo). The official install script was used without root:

```bash
curl -sSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
bash /tmp/dotnet-install.sh --channel 10.0 --install-dir "$HOME/.dotnet"
export PATH="$HOME/.dotnet:$PATH"
```

Reported versions:

```text
$ dotnet --list-sdks
10.0.404 [/home/deus/.dotnet/sdk]

$ dotnet --list-runtimes
Microsoft.AspNetCore.App 10.0.15 [/home/deus/.dotnet/shared/Microsoft.AspNetCore.App]
Microsoft.NETCore.App 10.0.15 [/home/deus/.dotnet/shared/Microsoft.NETCore.App]
```

Windows cross-targeting packs were restored from NuGet for the app:

- `Microsoft.WindowsDesktop.App.Ref` 10.0.15
- `Microsoft.NetCore.App.Runtime.win-x64` 10.0.15
- `Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.15

`EnableWindowsTargeting=true` is set in `src/GamepadOverlay.App/GamepadOverlay.App.csproj`.

## Restore

```bash
dotnet restore GamepadOverlay.slnx
```

Result: success. The first run restored all three projects and downloaded the Windows Desktop targeting/runtime packs. Later runs reported the projects up to date.

## Build

```bash
dotnet build GamepadOverlay.slnx -c Release --no-restore
```

Final result for this documentation pass:

```text
GamepadOverlay.Core -> src/GamepadOverlay.Core/bin/Release/net10.0/GamepadOverlay.Core.dll
GamepadOverlay.Tests -> src/GamepadOverlay.Tests/bin/Release/net10.0/GamepadOverlay.Tests.dll
GamepadOverlay.App -> src/GamepadOverlay.App/bin/Release/net10.0-windows/GamepadOverlay.dll

Build succeeded.
    0 Warning(s)
    0 Error(s)
```

This compiled the WPF XAML, WinForms tray code, XInput P/Invoke, hotkey code, and both project types on Linux. It is a cross-build, not a Windows run.

One initial build failure was fixed during development: `net10.0-windows` has TargetPlatformVersion 7.0 by default, so `SupportedOSPlatformVersion=10.0.17763.0` was invalid (NETSDK1135). The property was removed; Windows 10/11 support is declared in `app.manifest`.

## Tests

```bash
dotnet test src/GamepadOverlay.Tests/GamepadOverlay.Tests.csproj \
  -c Release --no-build
```

Final result:

```text
Passed!  - Failed: 0, Passed: 141, Skipped: 0, Total: 141, Duration: 71 ms
```

The first implementation had 56 tests; the appearance work added coverage. The final 141 tests are the relevant number for v1.2.0.

Coverage by test file:

- `NormalizationTests`: trigger 0/128/255 → 0/50.2/100, full trigger range, stick min/max/center, percent and steering clamping, NaN/infinity.
- `SteeringProcessorTests`: deadzone boundary, signed output, center hysteresis, disabled deadzone, full scale, deadzone clamping, reset.
- `FormattingTests`: `← 42%`, `0%`, `42% →`, rounding, clamping, out-of-range values.
- `ControllerTrackerTests`: lowest-index auto selection, no controllers, explicit selection, explicit disconnect/reconnect, automatic switch on disconnect, failed read, invalid preferred index.
- `OverlayModelTests`: LT → throttle, RT → brake, steering sign, disconnect zeroing, hysteresis reset on disconnect, configurable deadzone.
- `SettingsTests`: defaults, normalization/clamping, hotkey repair, clone independence, JSON round-trip including omission of computed `IsValid`, legacy settings migration.
- `AppearanceModelTests`: appearance defaults, explicit global-color inheritance flags, label/global-label serialization, normalized profiles.
- `AppearanceSettingsTests`: profile apply/save/rename/delete, name reservation and deduplication, import validation, schema rejection, and active-profile clearing.
- `OverlayLayoutTests`: base/scale metrics, shadow window margins, orientation, indicator order and visibility, label/percentage visibility, empty disconnected text.

These tests ran on Linux against the platform-independent `GamepadOverlay.Core` project. They do not test WPF, XInput, the tray, the hotkey, the settings window, or Windows APIs.

## Publish (historical cross-build)

The self-contained publish command documented in [Building](BUILDING.md#publish-a-self-contained-build) was exercised on this Linux host during early development. It succeeded and produced a single-file Windows GUI executable, confirming that the publish configuration compiled.

That local output predates v1.2.0 and is **not** the v1.2.0 release artifact. No local executable size, hash, or local ZIP is recorded here as v1.2.0 evidence. The v1.2.0 binaries are the CI-built release assets below; they were not downloaded or executed on this host.

### v1.2.0 release assets

The public v1.2.0 release provides:

```text
GamepadOverlay-Setup.exe       51,790,516 bytes  (~51.8 MB)
GamepadOverlay-win-x64.zip     71,621,547 bytes  (~71.6 MB)
```

The release ZIP is built by CI with `Compress-Archive` on Windows PowerShell. Its hash and the installer were not reproduced locally.

## Appearance studio verification (v1.2.0)

Linux verification only:

```bash
dotnet build GamepadOverlay.slnx -c Release --no-restore
dotnet test src/GamepadOverlay.Tests/GamepadOverlay.Tests.csproj -c Release --no-build
```

- Build: success, 0 warnings, 0 errors. WPF XAML (settings studio, controls, preview surface) compiled with the Windows Desktop reference packs.
- Tests: 141 passed, 0 failed.

Covered by the appearance tests: the platform-independent appearance model, explicit global-color inheritance flags, explicit label colors and global-label serialization, normalized profile serialization, shadow window margins, empty disconnected wording, layout metrics, profile rename/import/validation, settings migration, and JSON round-trips.

Covered by code/build only: explicit `UseGlobal…` flags instead of alpha-0 inheritance, accent-colored steering center/marker pens, secondary-text global labels, explicit label colors with Match fill, 1:1 scrollable preview, profile-selection clearing, custom-profile replacement confirmation, color/font save validation, shadow margins in window metrics, and empty disconnected wording.

**Not verified on this Linux host:** the appearance studio window layout, live preview rendering (including centering/scrolling and the rendered-size label), native color picker, installed-font enumeration and font validation, file dialogs, profile-list confirmation/interactions, DPI behavior, real overlay updates after Save, shadow rendering/clipping, and visual fidelity.

## CI and release pipeline

Workflow: `.github/workflows/build.yml`, job `windows` on `windows-latest`.

The workflow installs .NET 10, restores, builds, runs the core tests, publishes the self-contained `win-x64` single-file build, creates the portable ZIP, installs Inno Setup 6, and compiles the installer. It uploads the ZIP, installer, and TRX test results. A separate `release` job publishes a GitHub Release for `v*` tags with both assets.

Repository status at the time of this pass: Windows CI and the Inno Setup release pipeline are green for v1.2.0. This Linux host did not trigger or execute the workflow, and this document does not reproduce CI logs.

## What was not verified (and why)

1. **Windows runtime execution.** The exe was not run. This is an Arch Linux host with no Windows installation; Wine/Proton was out of scope.
2. **Overlay rendering, transitions, tray icon, hotkey registration, click-through, dragging, DPI behavior, multi-monitor clamping, and settings window interactions.** These need Windows. The WPF code compiled and the logic was reviewed, but no runtime observation or screenshot exists.
3. **XInput behavior and controller compatibility.** No physical controller was present. The Flydigi Vader 4 Pro was not connected. `XInputGetState` P/Invoke, the `xinput1_4.dll` → `xinput1_3.dll` fallback, and the gamepad struct layout compile but were not exercised on Windows.
4. **Single-file self-extraction.** WPF self-contained single-file publishing with `IncludeNativeLibrariesForSelfExtract` produced one exe on Linux, but the bundle was not started on Windows.
5. **GitHub Actions.** The pipeline is green on GitHub for v1.2.0, but it was not executed from this host; no local CI run is claimed.
6. **Inno Setup installer.** `ISCC.exe` is Windows-only and was not available on this host. `installer/GamepadOverlay.iss` was reviewed by hand; the release installer exists, but installation, Start Menu shortcuts, the Apps & features entry, `%LOCALAPPDATA%\Programs\GamepadOverlay`, and uninstall behavior were not exercised here.
7. **Code signing / SmartScreen.** The build is unsigned; no signing was attempted.

## Windows manual checklist

These must be checked on real Windows 10/11 x64 hardware with the actual controller. They were not verified on the Linux build machine. This checklist replaces the one previously in the root README.

- [ ] 1. Controller is recognized: it appears in `joy.cpl` and responds there.
- [ ] 2. `GamepadOverlay.exe` launches with no console window and the overlay appears at the bottom-right on first run.
- [ ] 3. LT moves the throttle bar smoothly from 0% to 100% and back.
- [ ] 4. RT moves the brake bar smoothly from 0% to 100% and back.
- [ ] 5. Left stick X steers left and right (`← n%` / `n% →`), including full deflection, and returns to `0%` at center.
- [ ] 6. In a **windowed** game the overlay stays on top and updates.
- [ ] 7. In **borderless fullscreen** the overlay stays on top and updates.
- [ ] 8. With click-through enabled, clicks over the overlay reach the game and do not move or activate the overlay.
- [ ] 9. The global hotkey toggles the overlay while the game is focused; after changing it in Settings, the new combination works.
- [ ] 10. Opacity, size, and position changes apply; the overlay cannot be dragged completely off-screen.
- [ ] 11. Settings (including position, hotkey, and controller choice) survive a full exit and relaunch.
- [ ] 12. Disconnecting the controller shows the disconnected state without a crash; reconnecting restores live values.
- [ ] 13. The Appearance studio opens with the live preview; moving colors, sliders, typography, indicator, and layout controls updates the preview immediately. The preview is 1:1 and scrollable; changing base size/scale visibly changes it, and the rendered-size text updates.
- [ ] 14. Applying each built-in preset updates the preview; **Save current as…** creates a custom profile; a built-in name is saved under a free custom name; replacing an existing custom profile asks for confirmation; editing afterwards shows **Active: Custom** and clears the profile selection.
- [ ] 15. All five indicator styles, per-indicator visibility, indicator order, horizontal/vertical orientation, scale, size, and an enabled drop shadow appear on the real overlay after Save without shadow clipping. Click-through, dragging, and hotkeys still work.
- [ ] 16. Each **Use global** checkbox inherits the corresponding global color without erasing the per-indicator color; **Use global label** uses the secondary text color; **Match fill** copies the effective fill; invalid hex input blocks Save; an unknown font name restores the previous font and shows an inline error.
- [ ] 17. Export a profile, import it back, and confirm it appears/applies. Invalid JSON shows a clear inline error. Importing over an existing custom profile asks before replacing. After editing, Export targets the current appearance rather than a stale selected profile.
- [ ] 18. Empty disconnected wording draws no text. Cancel discards appearance/profile edits; Save persists them across a restart. Controller, deadzone, position, and hotkey changes survive.

Also check the tray menu (show/hide, allow dragging, settings, exit) and that `%APPDATA%\GamepadOverlay\settings.json` is created.

## Notes

- No result in this document is fabricated or inferred from code alone. The untested items above are explicitly marked as unverified.
- The Windows recipient should run the checklist above, especially appearance items 13–18, before treating v1.2.0 as runtime-verified.
- If the single-file executable fails to start, the folder-based self-contained publish command in [Building](BUILDING.md#publish-a-self-contained-build) distinguishes a bundling issue from an application issue.

## 1.3.0 telemetry extension (unreleased)

Status: Linux cross-build and core-test verification for the **1.3.0 telemetry extension (unreleased)**. This is not a Windows runtime record and does not modify the v1.2.0 record above. The telemetry window, recording, playback, file dialogs, and dashboard rendering were compiled but were not executed on Windows hardware or with a controller.

Environment: same CachyOS Linux (x86_64) host as above, .NET SDK `10.0.404`, no controller connected, no Windows runtime.

### Commands

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet build GamepadOverlay.slnx -c Release
dotnet test src/GamepadOverlay.Tests/GamepadOverlay.Tests.csproj -c Release
```

### Build result

```text
GamepadOverlay.Core -> src/GamepadOverlay.Core/bin/Release/net10.0/GamepadOverlay.Core.dll
GamepadOverlay.App -> src/GamepadOverlay.App/bin/Release/net10.0-windows/GamepadOverlay.dll
GamepadOverlay.Tests -> src/GamepadOverlay.Tests/bin/Release/net10.0/GamepadOverlay.Tests.dll

Build succeeded.
    0 Warning(s)
    0 Error(s)
```

This cross-built the new telemetry XAML window, unified graph element and shared scale, settings additions, session store, and the existing WPF/WinForms/XInput code. It is a compile check only.

### Test result

```text
Passed!  - Failed:     0, Passed:   245, Skipped:     0, Total:   245, Duration: 88 ms - GamepadOverlay.Tests.dll (net10.0)
```

The 245-test run covers the earlier suite plus the new telemetry and unified-graph tests:

- `TelemetrySampleTests`: frame mapping, button/right-stick capture, disconnected samples, normalization, four-argument `RawGamepadState` compatibility, and the live LT → throttle / RT → brake mapping.
- `TelemetryGraphDataTests`: 9 cases for the pure window rules — a connected sample at t=0 with the window ending at 0 is renderable, empty/disconnected/out-of-window sets are empty, live tails are renderable, and window fractions map left/center/right, including a zero-end sample at the right edge.
- `TelemetryGraphScaleTests`: signed steering mapping across −100..+100, non-negative pedals above the emphasized zero line, non-finite and out-of-range clamping, and the combined-pedal `min(100, throttle + brake)` cap.
- Trigger-semantics regression in `SessionSerializerTests`: a high-LT frame and a high-RT frame round-trip through session JSON with `lt`/`rt`, then preserve throttle/brake through playback and analytics (averages, peaks, brake duration, and no false simultaneous-pedal time).
- `TelemetryHistoryTests`: capacity clamping, overwrite behavior, bounded and time-window snapshots, empty history.
- `SessionRecorderTests`: state transitions, interval gating, non-finite rejection, pause/resume clock behavior, sample caps, reset/stop behavior.
- `SessionSerializerTests`: short-key round-trips, wrong format/schema rejection, malformed and non-monotonic files, null/non-finite/negative samples, the sample-count limit, and duration recomputation.
- `SessionPlayerTests`: load, seek clamping, speed clamping, play-at-end restart, pause/stop, empty and null sessions, non-zero origin.
- `TelemetryAnalyticsTests`: fixture values, connected-only filtering, delta clamping, empty input, button rising edges.
- `TelemetryObservationTests`: positive and negative cases for all five rules, determinism, bounding, and rationale/signals.
- `TelemetrySettingsTests`: documented defaults, clamping, non-finite fallback, clone independence, and settings JSON round-trip/legacy defaults.

### Covered by code and build only

The dashboard window opens from the tray item, the five-tab layout, the unified graph's drawing and shared −100..+100 axis, value/button readouts, session recording from live frames, auto-save and Save As, session list/load/delete, playback controls and speed, analytics and observation presentation, dashboard opacity/geometry/density/color editing, and the tray/settings wiring were reviewed and compiled. Their Windows behavior was not observed. Disabling collection clears live history and pauses an active recording; re-enabling resumes it. That app-side lifecycle behavior is built but is not covered by the core test project and was not run on Windows here.

**Not verified on this host:**

- Opening the dashboard from the tray, closing it, reopening it, or bringing it to the front.
- Unified graph rendering: the shared axis and its 100/50/0/−50/−100 labels, the emphasized zero line, pedal traces rising from zero, legend checkboxes and their persisted visibility, history-window changes, value/button readouts, and connection state.
- The compact Live layout at the 760×520 minimum window size, including the graph's minimum height and the readout-strip spacing.
- Recording start/pause/resume/stop, interval behavior, automatic saving under `%APPDATA%\GamepadOverlay\sessions`, Save As, and session-list refresh/load/delete.
- Playback position, seek, speed, and their effect on the unified Live graph and playhead.
- Analytics and observation display for a real recorded session.
- Corrupt-session UI reporting and file-dialog behavior.
- Dashboard opacity, DPI behavior, window geometry persistence/reset, density, and color editing.
- XInput buttons and right/left stick Y capture on real hardware.
- Any Windows runtime launch of the application, or any screenshot.

The existing Windows manual checklist above still applies; telemetry items should be checked on Windows alongside it before treating the extension as runtime-verified.
