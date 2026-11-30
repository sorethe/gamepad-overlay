<h1 align="center">
  <img src="assets/logo/gamepad-overlay.svg" alt="GamepadOverlay logo" width="112">
  <br>
  GamepadOverlay
</h1>

<p align="center">
  <strong>Live throttle, brake, and steering overlay for XInput controllers on Windows.</strong>
</p>

<p align="center">
  <a href="https://github.com/sorethe/gamepad-overlay/releases/latest"><img src="https://img.shields.io/github/v/release/sorethe/gamepad-overlay?label=release&style=flat-square" alt="Latest release"></a>
  <a href="https://github.com/sorethe/gamepad-overlay/actions/workflows/build.yml"><img src="https://github.com/sorethe/gamepad-overlay/actions/workflows/build.yml/badge.svg?branch=main" alt="Build status"></a>
  <a href="#compatibility"><img src="https://img.shields.io/badge/Windows-10%2F11%20x64-0078D4?style=flat-square" alt="Windows 10/11 x64"></a>
  <a href="https://dotnet.microsoft.com/"><img src="https://img.shields.io/badge/.NET-10-512BD4?style=flat-square" alt=".NET 10"></a>
</p>

GamepadOverlay is a small, always-on-top Windows app that shows what your controller is doing while you drive: left-trigger throttle, right-trigger brake, and left-stick steering. It reads standard XInput state through the public Windows API — no hooks, no injection, no input simulation — so it works alongside a game instead of inside it. The overlay is click-through by default, can be shown or hidden with a global hotkey, and its entire look can be edited in a live-preview appearance studio. An optional local telemetry dashboard can graph, record, replay, and summarize the same controller input; it never opens unless you ask for it.

## Download

**[Latest release: v1.2.0](https://github.com/sorethe/gamepad-overlay/releases/latest)** · all builds are self-contained `win-x64` and need no .NET installation or administrator rights.

| Build | File | Size | Notes |
| --- | --- | --- | --- |
| Windows installer | [`GamepadOverlay-Setup.exe`](https://github.com/sorethe/gamepad-overlay/releases/latest/download/GamepadOverlay-Setup.exe) | ~51.8 MB | Per-user install, no admin prompt, Start Menu shortcut, optional desktop shortcut, uninstall entry |
| Portable ZIP | [`GamepadOverlay-win-x64.zip`](https://github.com/sorethe/gamepad-overlay/releases/latest/download/GamepadOverlay-win-x64.zip) | ~71.6 MB | Extract anywhere and run `GamepadOverlay.exe`; delete the folder to remove |

Sizes are rounded decimal megabytes for the v1.2.0 assets. Every release asset is also listed on the [releases page](https://github.com/sorethe/gamepad-overlay/releases).

### Development builds

Dev prereleases are built from the `dev` branch (currently 1.3.0 with the telemetry dashboard) and are published at [releases/tag/dev](https://github.com/sorethe/gamepad-overlay/releases/tag/dev). They are pre-release builds, not the stable release; use the latest stable release above for normal use.

> [!WARNING]
> The executables are not code-signed, so Windows SmartScreen may warn on first launch. Choose **More info → Run anyway** only if you downloaded the file from this repository. No elevation prompt is required.

## What it looks like

The overlay is a compact card with three indicators: a green **LT** bar for throttle, an amber **RT** bar for brake, and a blue horizontal gauge for steering, centered at `0%`. This schematic shows the default layout; it is not a screenshot.

![gameplay](sdgadsg.png)

Screenshots are pending a capture pass on Windows hardware; no runtime screenshots are published yet. The capture requirements and checklist are in the [screenshot capture guide](assets/screenshots/README.md).

## Features

### Controller monitoring

- **Throttle (LT)** and **brake (RT)** as smooth 0–100% bars.
- **Steering** from the left stick X axis, from `← 100%` through `0%` to `100% →`.
- **Deadzone with center hysteresis** (default 3%, configurable 0–20%, 0 disables filtering) to stop stick drift at center.
- **Automatic controller selection** (lowest connected XInput slot) or a fixed Controller 1–4.
- **Disconnect handling**: shows the disconnected state and resumes automatically when the controller returns.
- Polling runs at roughly 100 Hz and stops when the overlay is hidden, the dashboard is closed, and no recording is active.

### Telemetry dashboard (optional)

- **Tray-only dashboard** with Live, Sessions, Analytics, Observations, and Settings tabs; never opens at startup.
- **Unified live graph** on a shared time axis and −100..+100 vertical axis: signed steering, 0–100 throttle and brake pedals rising from an emphasized zero line, and an optional combined trace, with a 3–120 second visible history window, a bounded 12,000-sample buffer (~120 s at 100 Hz), and independently visible signals.
- **Session recording** with pause/resume/stop, a 10–200 ms sample interval, automatic saving to `%APPDATA%\GamepadOverlay\sessions`, and bounds from Max recording (1–120 min) with a sample cap clamped at 500,000.
- **Versioned JSON sessions** with metadata and compact per-sample keys; corrupt or newer files are reported without crashing.
- **Playback** with seek, play/pause/stop, and 0.25×–4× speed.
- **Analytics and observations** computed only from recorded XInput signals: pedal averages/peaks, consistency, steering changes, brake overlap, input variability, button presses, and deterministic patterns with supporting signals.
- **Dashboard customization**: opacity, size and position, layout density, visible signals, and colors. Settings persist in the `Telemetry` block of `settings.json`.

Detailed reference: [Telemetry dashboard](docs/TELEMETRY.md).

### Overlay system

- Always-on-top window; click-through by default so mouse input reaches the game.
- **Tray menu**: show/hide, allow dragging, settings, telemetry dashboard, exit. Double-clicking the tray icon toggles the overlay.
- **Global show/hide hotkey**, default `Ctrl+Shift+O`, registered with `RegisterHotKey` so it works while a game has focus.
- **Drag mode** from the tray or Settings; the new position is saved immediately and clamped to the virtual screen.
- Per-monitor DPI awareness (`PerMonitorV2`) and multi-monitor position clamping.
- No hooks, injection, process interaction, network access, or game integration. Optional local controller telemetry is separate from the overlay and never opens at startup. Alt+F4 hides the overlay; exit from the tray.

### Appearance customization

- **Appearance studio** with a 1:1 live preview using the same renderer as the real overlay.
- Five indicator styles: solid, gradient, line, segmented, and rounded progress.
- Global colors, typography, background, border, corner radius, shadow, padding, spacing, orientation, scale, indicator order, and visibility.
- Per-indicator overrides for fill, gradient end, track, border, text, label, dimensions, thickness, font size/weight/alignment, and spacing.
- Six built-in presets — **Default**, **Minimal**, **Dark**, **Light**, **High Contrast**, **Neon** — plus custom profiles.
- Import and export appearance profiles as UTF-8 JSON; profiles contain visual settings only, never position or input behavior.
- Changes apply to the real overlay on **Save**, without a restart.

## Compatibility

| Requirement | Details |
| --- | --- |
| OS | Windows 10 or Windows 11, x64 |
| Controller | Any XInput device; up to four slots. Primary target: Flydigi Vader 4 Pro in **XInput mode** (wired, dongle, or Bluetooth as supported by the controller) |
| Display mode | Windowed and borderless fullscreen |
| Runtime | Self-contained; .NET is bundled. No admin rights, console window, or background service |

**Exclusive fullscreen:** Windows bypasses the desktop compositor for exclusive-fullscreen games, so a normal topmost window usually cannot appear over them. Use the game's windowed or borderless mode. Some launchers also hide or reposition topmost windows; that behavior is outside the app's control.

**No injection:** GamepadOverlay never hooks, injects into, or modifies a game process. It only polls XInput, so it cannot draw inside a game's swap chain and does not interact with anti-cheat beyond reading public controller state.

DirectInput-only controllers and non-XInput modes are not supported. If a device does not appear as an Xbox controller in `joy.cpl`, the overlay cannot see it either.

## Quick start

1. **Download and install** `GamepadOverlay-Setup.exe` from the [latest release](https://github.com/sorethe/gamepad-overlay/releases/latest), or extract the portable ZIP and run `GamepadOverlay.exe`.
2. **Launch GamepadOverlay** from the Start Menu (installer) or the extracted folder (portable). On first run it appears in the bottom-right of the primary screen and adds a tray icon.
3. **Connect the controller in XInput mode.** Press `Win+R`, run `joy.cpl`, open **Properties**, and confirm sticks and triggers move. This is the same state the overlay reads.
4. **Drive.** LT fills the throttle bar, RT fills the brake bar, and the left stick moves the steering gauge.
5. **Customize.** Right-click the tray icon → **Settings...** to change position, click-through, controller, deadzone, and hotkey, or open the **Appearance** tab for colors, layout, presets, and profiles.
6. **Inspect telemetry (optional).** Right-click the tray icon → **Telemetry dashboard...** for live graphs, recordings, playback, analytics, and observations. The overlay keeps working while the dashboard is open or closed.
7. **Show/hide** with `Ctrl+Shift+O`. To move the overlay, tick **Allow dragging** in the tray (temporarily disables click-through), drag it, then untick it.

Full instructions: [User guide](docs/USER_GUIDE.md).

## Configuration

Settings are stored in `%APPDATA%\GamepadOverlay\settings.json` and written atomically after Save or a position change. Delete the file to reset everything.

| Setting | Default | Notes |
| --- | --- | --- |
| Click-through | On | Mouse input passes to the game; disable to drag |
| Controller | Auto | Lowest connected XInput slot, or Controller 1–4 |
| Deadzone | 3% | 0–20%; 0 disables center filtering |
| Hotkey | `Ctrl+Shift+O` | Global show/hide; at least one modifier required |
| Appearance | Default preset | Colors, typography, layout, per-indicator styling, scale |
| Position | Bottom-right | Saved after dragging or Save; clamped on-screen |
| Telemetry collection | On | Off clears live history and pauses an active recording; re-enabling resumes it. The overlay is unaffected. |
| Telemetry history | 15 s | Visible graph window, 3–120 s |
| Sample interval | 20 ms | 10–200 ms for dashboard and recordings |
| Auto-save sessions | On | Save completed recordings under `%APPDATA%\GamepadOverlay\sessions` |
| Dashboard | 1000 × 720 DIPs | Opacity 0.3–1.0, density 0.8–1.4×, custom colors; position remembered |

Appearance profiles live under `Appearance.CustomProfiles` in the same file. They never move the overlay or change controller, deadzone, click-through, or hotkey settings. Dashboard settings live under `Telemetry`; older files without that block receive defaults, and no game data is stored.

Detailed reference: [User guide — settings](docs/USER_GUIDE.md#settings-and-configuration).

## Troubleshooting

- **No controller / `NO CONTROLLER`** — verify the device in `joy.cpl` and switch it to XInput mode.
- **Overlay not visible over a game** — use windowed or borderless fullscreen; exclusive fullscreen bypasses desktop composition.
- **Cannot move the overlay** — enable **Allow dragging** in the tray or turn off click-through in Settings.
- **Hotkey does nothing** — another app owns the combination; choose a different one in Settings.
- **Settings not saving** — check write access to `%APPDATA%\GamepadOverlay`; corrupt JSON is ignored and defaults load.
- **Telemetry dashboard or sessions** — open it from the tray, confirm collection is enabled, and check the sessions folder; corrupt or newer session files are reported, not fatal.

More solutions: [Troubleshooting](docs/TROUBLESHOOTING.md).

## Development

The app targets .NET 10 (`net10.0-windows`, WPF). The platform-independent core and its xUnit tests also build and run on Linux; the WPF project can be cross-built on Linux with `EnableWindowsTargeting`, but Windows runtime behavior still requires Windows.

```bash
dotnet build GamepadOverlay.slnx -c Release
dotnet test src/GamepadOverlay.Tests/GamepadOverlay.Tests.csproj -c Release
```

Build, publish, CI, and installer details: [Building](docs/BUILDING.md). Architecture and data flow: [Architecture](docs/ARCHITECTURE.md).

## Documentation

| Document | Contents |
| --- | --- |
| [User guide](docs/USER_GUIDE.md) | Install, controller setup, overlay, tray, hotkey, settings, appearance studio, profiles, telemetry, persistence |
| [Telemetry dashboard](docs/TELEMETRY.md) | Dashboard tabs, the unified live graph, recording, playback, session format, analytics, observations, customization, limitations |
| [Building](docs/BUILDING.md) | .NET 10 setup, Linux cross-build, publish commands, CI, installer |
| [Architecture](docs/ARCHITECTURE.md) | Projects, components, data flow, persistence, tests |
| [Troubleshooting](docs/TROUBLESHOOTING.md) | Controller, fullscreen, click-through, hotkey, settings, SmartScreen, appearance, import errors |
| [Verification](docs/VERIFICATION.md) | What was built and tested on Linux, and what still needs Windows hardware |
| [Contributing](CONTRIBUTING.md) | Bug reports, development setup, code organization, PR expectations |
| [Changelog](CHANGELOG.md) | Unreleased changes and release history from v1.0.0 to v1.2.0 |

## License

No license file has been added yet. The source is publicly visible for review and contribution, but the project is **not yet formally licensed** for reuse or redistribution. A license will be chosen and added separately; until then, do not assume permission to copy, modify, or redistribute the code beyond what GitHub's terms and applicable law allow.

## Acknowledgements

Built with [.NET 10](https://dotnet.microsoft.com/) and WPF; controller input comes from the Windows [XInput](https://learn.microsoft.com/windows/win32/xinput/getting-started-with-xinput) API. Tests use [xUnit](https://xunit.net/); the installer is built with [Inno Setup](https://jrsoftware.org/isinfo.php); CI runs on GitHub Actions.
