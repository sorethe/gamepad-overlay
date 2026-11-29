# GamepadOverlay

A small always-on-top Windows overlay that shows live inputs from an
Xbox-compatible (XInput) controller while you play. Built for a Flydigi Vader 4
Pro in XInput mode, but any XInput device works.

It is read-only: it polls `XInputGetState` and never installs hooks, injects
into games, or simulates input.

```
┌──────────────────────────────┐
│   LT                 RT      │
│  ┌──┐               ┌──┐     │
│  │  │               │  │     │   LT = throttle (green)
│  │  │               │  │     │   RT = brake    (amber)
│  │  │               │  │     │
│  └──┘               └──┘     │
│   72%               38%      │
│                              │
│  ───────────┼────────────    │   left stick X = steering (blue)
│            0%                │
└──────────────────────────────┘
```

## Features

- Throttle (LT) and brake (RT) vertical bars, 0–100%.
- Steering from the left stick X axis, −100% to +100%, with a visible center.
- Deadzone with center hysteresis (default 3%, configurable, 0 disables).
- Auto-detects controllers; select a specific controller if several are
  connected.
- Click-through by default. A tray item ("Allow dragging") temporarily disables
  it so the overlay can be moved.
- Global show/hide hotkey, default `Ctrl+Shift+O`, works while a game is
  focused.
- Tray icon: show/hide, allow dragging, settings, exit.
- Appearance studio with live preview: global colors, typography, per-indicator
  styles, layout/order/visibility, scale, built-in presets and custom profiles.
- Import and export appearance profiles as UTF-8 JSON.
- Opacity, size, position, click-through, controller, deadzone and hotkey are
  persisted to `%APPDATA%\GamepadOverlay\settings.json`.
- Self-contained `win-x64` build: no .NET installation and no administrator
  rights required.
- No console window.

## Requirements

- Windows 10 or Windows 11, x64.
- An Xbox-compatible controller. With the Flydigi Vader 4 Pro, use its XInput
  mode (wired, dongle or Bluetooth as supported by the controller).
- No additional software for the portable build.

DirectInput-only controllers and non-XInput modes are not supported.

## Install on Windows

Requires Windows 10 or Windows 11, x64.

1. Open the repository's **Releases** page and download
   `GamepadOverlay-Setup.exe` from the latest release.
2. Run it. It installs per user with no administrator prompt, under
   `%LOCALAPPDATA%\Programs\GamepadOverlay`, and adds a Start Menu shortcut.
   A desktop shortcut is offered as an optional extra.
3. Launch **GamepadOverlay** from the Start Menu.

The executable is not code-signed. If Windows SmartScreen shows a warning,
choose **More info → Run anyway** only if you trust the source/build.

### Portable ZIP (no install)

1. Download `GamepadOverlay-win-x64.zip` from the same release, or from a
   GitHub Actions run artifact.
2. Extract it to any folder.
3. Run `GamepadOverlay.exe`.

The build is self-contained and single-file, so the extracted folder only needs
that executable (plus the README if included). Unlike the installer, a portable
copy is not registered in Apps & features and is removed by deleting the
folder; settings still live in `%APPDATA%\GamepadOverlay`.

### Settings location

```
%APPDATA%\GamepadOverlay\settings.json
```

Delete this file to reset all settings.

## Connect and verify the controller

1. Connect the controller in XInput mode.
2. Press `Win+R`, run `joy.cpl`, and open **Properties** for the controller.
3. Move the sticks and press the triggers. Windows should show live values.

If the controller does not appear as an Xbox controller in `joy.cpl`, the
overlay cannot see it either. Switch the controller to XInput mode and check the
USB port/receiver. XInput exposes up to four controller slots.

## Using the overlay

- **LT** fills the green bar: throttle 0–100%.
- **RT** fills the amber bar: brake 0–100%.
- The blue horizontal gauge is steering: `← 42%`, `0%`, or `42% →`.
- Trigger values are computed from the raw 0–255 byte (`value / 255 * 100`).
- If no controller is available, the steering line reads `NO CONTROLLER` and
  the values show `—`. Reconnecting resumes automatically without a restart.
- The overlay starts in the bottom-right of the primary screen on first run.

### Tray menu

- **Show overlay** — toggles the overlay (same as the hotkey).
- **Allow dragging (disables click-through)** — lets the mouse reach the
  overlay so you can drag it. Untick when done.
- **Settings...** — opens the configuration window.
- **Exit** — unregisters the hotkey, stops polling, removes the tray icon and
  exits.

Double-clicking the tray icon also toggles the overlay.

### Click-through

Click-through is enabled by default. The overlay applies
`WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_LAYERED` so mouse clicks pass
through to the game and the overlay does not take focus. To move it, disable
click-through from the tray or settings, drag it with the left mouse button,
then re-enable click-through. The position is saved after the drag.

### Global hotkey

Default: `Ctrl+Shift+O` — show/hide the overlay. It is registered with
`RegisterHotKey`, so it works while another application or game has focus.

To change it, open Settings, click the hotkey field and press the new
combination. At least one of Ctrl, Alt, Shift or Win is required. If Windows
rejects the combination because another application already owns it, the
settings window shows a clear error and the previous hotkey stays active.
Changing the hotkey re-registers it immediately. It is unregistered on exit.

## Configuration

| Setting | Default | Notes |
|---|---|---|
| Opacity | 85% | 20–100% window opacity; stored as `Appearance.Current.OverlayOpacity` |
| Width | 236 px | 180–480 DIPs; stored as `Appearance.Current.Width` |
| Height | 196 px | 140–360 DIPs; stored as `Appearance.Current.Height` |
| Position X/Y | bottom-right | DIPs; clamped to the virtual screen |
| Click-through | on | mouse passes through; off allows dragging |
| Controller | Auto | lowest connected XInput index, or Controller 1–4 |
| Deadzone | 3% | 0–20% of full stick deflection; 0 disables |
| Hotkey | Ctrl+Shift+O | global show/hide |
| Appearance | built-in default | colors, background, border, radius, shadow, scale, padding, typography, per-indicator styling and profiles |

Settings are applied when you press **Save**. Position changes from dragging
are saved immediately. Window size and position are clamped to the virtual
screen so the overlay cannot be left completely off-screen. The settings file
is written atomically (temporary file + replace).

Appearance now owns opacity and dimensions as well as colors, typography and
per-indicator styling. Profiles contain only appearance values; functional
settings (position, click-through, controller, deadzone and hotkey) are never
part of a profile, so switching profiles cannot move the overlay or change
input behavior. Settings files written by older versions with top-level
`Opacity`, `OverlayWidth` and `OverlayHeight` keys are migrated into
`Appearance.Current` when loaded, and those legacy keys are no longer written.

Rendering follows `Appearance.Current` immediately, without a restart.
`Scale` multiplies the base width and height; the content window is clamped to
180–960 × 140–720 DIPs (base sizes remain 180–480 × 140–360) and content
scales to fit. When the drop shadow is enabled, the window grows by
`ceil((ShadowBlur + ShadowDepth) × Scale)` on every side so the shadow is not
clipped; the card stays centered in the remaining content area. In horizontal
orientation the throttle and brake bars share a row and steering gets its own
row below or above according to `IndicatorOrder`; vertical orientation stacks
the visible indicators in order. Hidden indicators collapse, and each
indicator's own dimensions, colors, border, radius, style and text settings
apply independently. Global fill, track, border, value-text and label colors
are opt-in through explicit `UseGlobal…` flags; toggling a flag does not
overwrite the indicator's stored color. The accent color drives the steering
center tick and value marker, and the secondary text color is the optional
global label color. “Match fill” copies the indicator's effective fill into
its explicit label color.

Example `settings.json` (omitted appearance properties use the built-in
defaults):

```json
{
  "Appearance": {
    "Current": {
      "OverlayOpacity": 0.85,
      "Width": 236,
      "Height": 196,
      "BackgroundColor": "#FF0B0E14",
      "BackgroundOpacity": 0.9333333333333333,
      "FontFamily": "Segoe UI"
    },
    "CustomProfiles": [],
    "ActiveProfileName": "Default"
  },
  "HasPosition": true,
  "PositionX": 1650,
  "PositionY": 820,
  "ClickThrough": true,
  "ControllerIndex": -1,
  "DeadzonePercent": 3,
  "Hotkey": {
    "Modifiers": "Control, Shift",
    "VirtualKey": 79
  }
}
```

`ControllerIndex` is `-1` for auto, or `0`–`3` for the XInput slots shown as
Controller 1–4 in the UI. Positions are WPF device-independent units.

## Appearance studio

Open **Settings → Appearance**. The studio keeps a live preview on the right
while you move between tabs. The preview uses the same `OverlaySurface` as the
real overlay with simulated input (throttle 72%, brake 38%, steering −35%) and
can show the disconnected state. It is hosted 1:1 in a scrollable area, so
base size, scale and shadow margins visibly change; large overlays scroll
instead of being shrunk to fit. The preview header shows the rendered window
size. It always reflects the working copy; nothing is saved until **Save**, and
**Cancel** discards all appearance/profile edits.

Tabs:

- **General** — overlay opacity, base width/height, scale, background opacity,
  border thickness, corner radius, shadow enable/opacity/blur/depth, and the
  disconnected-state wording/color. Empty disconnected wording draws no text.
- **Colors** — global accent, primary/secondary text, fill, indicator track,
  overlay background, overlay border and shadow colors. Accent controls the
  steering center/marker; secondary text is the global label color. Every color
  has a swatch, ARGB hex field and native picker; the picker preserves alpha.
  Invalid hex input blocks saving and points at the field.
- **Typography** — installed Windows font family (editable combo), global font
  size/weight for labels, text opacity, label alignment, and master
  label/percentage visibility. Unknown font names are rejected, not saved; the
  field restores the previous/valid font with an inline message.
- **Indicators** — independent Throttle (LT), Brake (RT) and Steering editors:
  visibility, label, explicit label color, “Use global label” (secondary text)
  and “Match fill”, label/percentage visibility, fill/gradient/track/border/
  value-text colors, explicit “Use global” checkboxes, track opacity,
  dimensions, thickness, corner radius, style, value text size/weight/alignment
  and spacing. The per-indicator color is preserved when “Use global” is
  toggled.
- **Layout** — orientation, content alignment, padding, spacing, indicator
  order (Move up/down) and per-indicator visibility. Order and visibility stay
  in sync with the Indicators tab.
- **Presets** — built-in presets, custom profiles, Apply, Save current as…,
  Rename, Delete, Restore default, and UTF-8 JSON Import/Export. The active
  profile is shown as its name or **Custom**. Editing any value clears the
  profile selection so Export targets the current appearance.

Built-in presets are immutable: apply one, then **Save current as…** to create
an editable custom profile. A built-in name is automatically converted to a
free custom name. Saving over an existing custom profile asks for confirmation;
cancelling leaves the old profile untouched. Profiles are stored under
`Appearance.CustomProfiles` in `settings.json`. The shipped default is the
**Default** preset.

Saved appearance changes are applied to the real overlay immediately, without a
restart. Scale multiplies the base width/height; the content window is clamped
to 180–960 × 140–720 DIPs and content scales to fit. An enabled shadow adds its
margin to the rendered window.

### Deadzone behavior

The deadzone is applied to the normalized stick magnitude. Until the stick
leaves the deadzone the steering output is exactly 0. Once the axis engages,
1 percentage point of hysteresis keeps it engaged down to
`deadzone − 1%`, and the value is rescaled across the remaining range; this
prevents physical jitter at the threshold from flickering between 0 and a
value. The final fraction of a percent is therefore a smooth 0–1% ramp while
engaged. Set the deadzone to 0 to disable filtering entirely (hysteresis also
becomes 0).

## Fullscreen limitations

- **Borderless/windowed fullscreen:** the overlay is a normal topmost window,
  so it is composited over the game and remains visible.
- **Exclusive fullscreen:** Windows bypasses the desktop compositor for
  exclusive fullscreen games. A topmost external window usually cannot appear
  over them. Use the game's borderless/windowed mode.
- Some games/launchers deliberately hide or reposition other topmost windows;
  fullscreen behavior is outside the overlay's control.
- There are no hooks or injection, so the overlay cannot draw inside a game's
  swap chain. It also cannot be detected as an injected overlay by anti-cheat
  software; it only reads XInput through the public API.
- Multiple monitors and DPI changes are supported via PerMonitorV2 and virtual
  screen clamping. On mixed-DPI setups Windows may adjust a restored position
  slightly; it is clamped back on-screen.

## Troubleshooting

**No controller / `NO CONTROLLER`**

- Run `joy.cpl`; if the device is absent there, fix the connection or switch to
  XInput mode.
- Only four XInput controllers are addressable. Disconnect unused virtual
  controllers.
- If a specific controller is selected in Settings and it is disconnected, the
  overlay intentionally stays in the no-controller state even if another
  controller is present. Select **Auto** or the connected slot.

**Overlay is not visible in a game**

- Use windowed or borderless fullscreen. Exclusive fullscreen bypasses the
  desktop compositor.
- Check that the tray item **Show overlay** is ticked.
- A game running as administrator may be above non-elevated topmost windows;
  this app does not request elevation.

**Cannot move the overlay**

- Enable **Allow dragging** in the tray or disable click-through in Settings.
  With click-through on, mouse input is intentionally passed to the game.

**Hotkey does nothing or Settings reports a conflict**

- Another application owns the combination. Record a different one in
  Settings. A failed change leaves the previous hotkey registered.
- Some keyboard vendor utilities reserve combinations before Windows sees them.

**Settings are not saved**

- Check permissions on `%APPDATA%\GamepadOverlay`. A warning is shown once per
  session if the file cannot be written.
- Corrupt JSON is ignored and defaults are loaded; delete the file to reset.

**SmartScreen warning**

The exe is unsigned. Use **More info → Run anyway**, or build from source
yourself.

**Overlay never appears**

- Check the tray overflow area; the overlay starts at the bottom-right of the
  primary screen.
- Delete `settings.json` to reset a bad saved position/size.

## Building from Arch Linux (cross-build)

Windows runtime behavior is not tested on Linux. This machine only cross-builds
and runs the platform-independent tests.

Install the .NET 10 SDK without root using the official script (this is what the
reference build used):

```bash
curl -sSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
bash /tmp/dotnet-install.sh --channel 10.0 --install-dir "$HOME/.dotnet"
export PATH="$HOME/.dotnet:$PATH"
dotnet --list-sdks
```

Alternatively, on Arch/CachyOS with root access:
`sudo pacman -S dotnet-sdk` (or `dotnet-sdk-bin`).

The WPF project sets `EnableWindowsTargeting=true`, which lets the Linux SDK
restore the Windows Desktop targeting/ref packs from NuGet.

From the repository root:

```bash
dotnet restore GamepadOverlay.slnx
dotnet build GamepadOverlay.slnx -c Release --no-restore
dotnet test src/GamepadOverlay.Tests/GamepadOverlay.Tests.csproj -c Release --no-build

dotnet publish src/GamepadOverlay.App/GamepadOverlay.App.csproj \
  -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:DebugType=None -p:DebugSymbols=false \
  -o dist/GamepadOverlay-win-x64
```

This produces `dist/GamepadOverlay-win-x64/GamepadOverlay.exe`, a single
self-contained GUI executable. It cannot be executed on Linux.

If a recipient hits a startup problem with the single-file bundle, the same
self-contained build can be produced as a folder (many files) instead:

```bash
dotnet publish src/GamepadOverlay.App/GamepadOverlay.App.csproj \
  -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=false \
  -p:DebugType=None -p:DebugSymbols=false \
  -o dist/GamepadOverlay-win-x64-folder
```

The single-file path is the default distribution; the folder form is the
fallback described in `VERIFICATION.md` because Windows execution could not be
tested on this Linux machine.

Create the portable ZIP locally (this machine has no `zip` binary, so the
built-in Python zip tool is used):

```bash
cp README.md dist/GamepadOverlay-win-x64/
(cd dist/GamepadOverlay-win-x64 && \
  python3 -m zipfile -c ../GamepadOverlay-win-x64.zip GamepadOverlay.exe README.md)

# Alternatively, if the zip utility is installed:
# (cd dist/GamepadOverlay-win-x64 && zip -r ../GamepadOverlay-win-x64.zip .)
```

`dist/` and local build outputs are git-ignored.

### Solution format

The solution is `GamepadOverlay.slnx` (the .NET 10 SDK default). Visual Studio
2022 17.13+ and the .NET 10 CLI open it.

## GitHub Actions release process

Workflow: `.github/workflows/build.yml`, runner `windows-latest`.

It runs on pushes to `main`, pull requests, tags matching `v*`, and manually via
**Actions → build → Run workflow**.

Steps:

1. Check out and install the latest .NET 10 SDK (`10.0.x`).
2. `dotnet restore` the solution.
3. `dotnet build -c Release --no-restore`.
4. `dotnet test` the core test project (Release, TRX logger).
5. Publish self-contained `win-x64` single-file to
   `dist/GamepadOverlay-win-x64`.
6. Copy `README.md` into the portable folder and create
   `dist/GamepadOverlay-win-x64.zip` with `Compress-Archive`.
7. Install Inno Setup 6 with Chocolatey (`choco install innosetup -y`) and
   compile `installer/GamepadOverlay.iss` into
   `dist/GamepadOverlay-Setup.exe`. `ISCC.exe` is located with `Get-Command`
   or the standard install paths; if it is missing or compilation fails, the
   job fails instead of skipping the installer.
8. Upload the ZIP and installer as the `GamepadOverlay-win-x64` artifact and
   the TRX test results. The artifact upload runs even if an earlier step
   fails, so the portable ZIP stays downloadable.

To release, push a tag matching `v*`:

```bash
git tag v1.0.0
git push origin v1.0.0
```

The workflow then builds everything on `windows-latest` and a separate
`release` job publishes a GitHub Release for the tag with generated release
notes, attaching `GamepadOverlay-win-x64.zip` and
`GamepadOverlay-Setup.exe`. No manual download/upload step is needed. The
installer version derives from the tag (the leading `v` is stripped, for
example `v1.2.0` → `1.2.0`); untagged builds use `0.0.0`.

## Manual verification checklist (Windows recipient)

These must be checked on real Windows hardware; they were not verified on the
Linux build machine.

- [ ] 1. Controller is recognized: it appears in `joy.cpl` and responds there.
- [ ] 2. `GamepadOverlay.exe` launches with no console window and the overlay
      appears at the bottom-right (first run).
- [ ] 3. LT moves the throttle bar smoothly from 0% to 100% and back.
- [ ] 4. RT moves the brake bar smoothly from 0% to 100% and back.
- [ ] 5. Left stick X steers left and right (`← n%` / `n% →`), including full
      deflection, and returns to `0%` at center.
- [ ] 6. In a **windowed** game the overlay stays on top and updates.
- [ ] 7. In **borderless fullscreen** the overlay stays on top and updates.
- [ ] 8. With click-through enabled, clicks over the overlay reach the game and
      do not move/activate the overlay.
- [ ] 9. The global hotkey toggles the overlay while the game is focused;
      after changing it in Settings, the new combination works.
- [ ] 10. Opacity, size and position changes apply; the overlay cannot be
      dragged completely off-screen.
- [ ] 11. Settings (including position, hotkey and controller choice) survive a
      full exit and relaunch.
- [ ] 12. Disconnecting the controller shows `NO CONTROLLER` without a crash;
      reconnecting restores live values.
- [ ] 13. The Appearance studio opens with the live preview; moving colors,
      sliders, typography, indicator and layout controls updates the preview
      immediately. The preview is 1:1 and scrollable; changing base size/scale
      visibly changes it, and the rendered size text updates.
- [ ] 14. Applying each built-in preset updates the preview; “Save current as…”
      creates a custom profile; a built-in name is saved under a free custom
      name; replacing an existing custom profile asks for confirmation; editing
      afterwards shows **Active: Custom** and clears the profile selection.
- [ ] 15. All five indicator styles, per-indicator visibility, indicator order,
      horizontal/vertical orientation, scale, size and an enabled drop shadow
      appear on the real overlay after Save without shadow clipping.
      Click-through, dragging and hotkeys still work.
- [ ] 16. Each “Use global” checkbox inherits the corresponding global color
      without erasing the per-indicator color; “Use global label” uses the
      secondary text color; “Match fill” copies the effective fill; invalid hex
      input blocks Save; an unknown font name restores the previous font and
      shows an inline error.
- [ ] 17. Export a profile, import it back, and confirm it appears/applies.
      Invalid JSON shows a clear inline error. Importing over an existing custom
      profile asks before replacing. After editing, Export targets the current
      appearance rather than a stale selected profile.
- [ ] 18. Empty disconnected wording draws no text. Cancel discards
      appearance/profile edits; Save persists them across a restart.
      Controller, deadzone, position and hotkey changes survive.

Also check the tray menu (show/hide, allow dragging, settings, exit) and that
`%APPDATA%\GamepadOverlay\settings.json` is created.

## Project layout

```
GamepadOverlay.slnx
src/
  GamepadOverlay.Core/     net10.0, no Windows references
    InputNormalization     trigger/stick percentage conversion and clamping
    SteeringProcessor      deadzone + center hysteresis
    OverlayModel           raw frame -> displayed values
    ControllerTracker      auto/explicit selection and lifecycle
    ValueFormat            "← 42%", "0%", "42% →"
    AppSettings            persisted model + normalization
    Appearance/            colors, per-indicator appearance, presets, profiles,
                           layout metrics and profile JSON
    IControllerProvider    abstraction used by tests/fake
  GamepadOverlay.App/      net10.0-windows, WPF WinExe
    XInput/XInputProvider  XInputGetState P/Invoke (1_4, fallback 1_3)
    ControllerPollService  100 Hz background polling -> Dispatcher
    OverlayWindow          hosts the reusable OverlaySurface
    Controls/OverlaySurface appearance-driven renderer used live and in preview
    Controls/ColorField    swatch + ARGB hex + native picker
    Controls/SliderField   labeled numeric editor
    Settings/AppearanceStudio  appearance tabs, profiles, import/export
    Settings/IndicatorEditor   per-indicator editor
    SettingsWindow         settings studio (General + Appearance)
    HotkeyManager          RegisterHotKey + WM_HOTKEY
    Tray/TrayIcon          WinForms NotifyIcon menu
    SettingsStore          %APPDATA% JSON persistence
  GamepadOverlay.Tests/    net10.0 xUnit tests (run on Linux)
.github/workflows/build.yml
installer/GamepadOverlay.iss
```

The core has no WPF/Windows dependency and is unit tested on Linux. The WPF
project owns all platform code.

## Scope and privacy

- Reads standard XInput controller state only.
- No network access.
- No telemetry.
- No input simulation, hooks, injection, or process interaction.
- Settings stay in `%APPDATA%`.
