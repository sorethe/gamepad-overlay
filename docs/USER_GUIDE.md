# User guide

GamepadOverlay is a tray application for Windows 10/11 x64 that draws a small, always-on-top overlay with throttle, brake, and steering values from an XInput controller. It reads controller state only; it does not hook or modify games.

- [Install and launch](#install-and-launch)
- [Verify the controller](#verify-the-controller)
- [Use the overlay](#use-the-overlay)
- [Tray menu](#tray-menu)
- [Click-through and dragging](#click-through-and-dragging)
- [Show/hide hotkey](#showhide-hotkey)
- [Settings and configuration](#settings-and-configuration)
- [Appearance studio](#appearance-studio)
- [Telemetry dashboard](#telemetry-dashboard)
- [Where settings are stored](#where-settings-are-stored)
- [Fullscreen behavior](#fullscreen-behavior)
- [Uninstall](#uninstall)

## Install and launch

### Installer

1. Download `GamepadOverlay-Setup.exe` from the [latest release](https://github.com/sorethe/gamepad-overlay/releases/latest).
2. Run it. The installer is per user and does not request administrator rights.
3. It installs under `%LOCALAPPDATA%\Programs\GamepadOverlay`, adds a Start Menu shortcut, and offers an optional desktop shortcut.
4. Launch **GamepadOverlay** from the Start Menu.

The installer registers an uninstall entry in **Settings → Apps → Installed apps** (or **Apps & features** on Windows 10).

### Portable ZIP

1. Download `GamepadOverlay-win-x64.zip` from the same release.
2. Extract it to any folder.
3. Run `GamepadOverlay.exe`.

The portable build is self-contained and single-file. It is not listed in Installed apps and is removed by deleting the folder. Settings are still stored in `%APPDATA%\GamepadOverlay`, so they are shared with an installed copy.

### First launch

The overlay appears in the bottom-right of the primary screen and a tray icon is created. There is no main window and no console window. The app runs until you choose **Exit** from the tray.

If Windows SmartScreen warns about an unsigned executable, choose **More info → Run anyway** only when the file came from this repository or you built it yourself.

## Verify the controller

GamepadOverlay sees exactly what XInput reports, so verify the device first:

1. Connect the controller in **XInput mode**. With a Flydigi Vader 4 Pro, select its XInput mode; wired, dongle, and Bluetooth work as supported by the controller.
2. Press `Win+R`, run `joy.cpl`, and open **Properties** for the controller.
3. Move the sticks and press LT/RT. Windows should show live values.

If the device is absent or does not respond in `joy.cpl`, the overlay cannot read it. Try another USB port or receiver, and check that no DirectInput-only mode is selected.

XInput exposes four controller slots. **Auto** selects the lowest connected slot; you can pin Controller 1–4 in Settings. If a pinned controller disconnects, the overlay intentionally shows the disconnected state instead of switching to another pad.

## Use the overlay

- **LT** fills the green vertical bar: throttle, 0–100%.
- **RT** fills the amber vertical bar: brake, 0–100%.
- The blue horizontal gauge is steering from the left stick X axis: `← 42%`, `0%`, or `42% →`.
- Trigger percentages are derived from the raw 0–255 byte; steering is normalized from the signed stick axis.
- With no controller, the overlay shows the disconnected text and missing-value placeholders. Reconnecting resumes automatically.

A configurable deadzone (default 3%) suppresses stick drift around center. Once the stick leaves the deadzone, 1 percentage point of hysteresis keeps steering engaged down to `deadzone − 1%`, preventing flicker at the threshold. Set the deadzone to 0 to disable filtering.

Values are smoothed briefly on screen, but the underlying readings are polled at roughly 100 Hz. Polling stops only when the overlay is hidden, the telemetry dashboard is closed, and no recording is active, so a dashboard or recording keeps working with the overlay hidden.

## Tray menu

Right-click the tray icon:

| Item | Behavior |
| --- | --- |
| **Show overlay** | Checked while the overlay is visible; toggles it, like the hotkey |
| **Allow dragging (disables click-through)** | Turns click-through off so the overlay can be dragged; untick to restore click-through |
| **Settings...** | Opens the settings window |
| **Telemetry dashboard...** | Opens or focuses the optional telemetry window; it never opens at startup |
| **Exit** | Unregisters the hotkey, stops polling, removes the tray icon, saves settings, and exits |

Double-clicking the tray icon also toggles the overlay. If the icon is not visible, check the tray overflow area.

Alt+F4 on the overlay hides it instead of exiting the app.

## Click-through and dragging

Click-through is on by default. The overlay is marked `WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_LAYERED`, so mouse clicks pass to the game and the overlay does not take focus.

To move it:

1. Enable **Allow dragging** in the tray, or turn off **Click-through** in Settings.
2. Drag the overlay with the left mouse button.
3. Re-enable click-through. The new position is saved immediately and clamped to the virtual screen.

If the overlay is left partly off-screen after a monitor change, it is clamped back when shown or when position is applied. On mixed-DPI setups Windows may adjust a restored position slightly.

## Show/hide hotkey

The default is `Ctrl+Shift+O`. It is registered with `RegisterHotKey` on the overlay window, so it keeps working while another application or game has focus, and it is unregistered on exit.

To change it, open **Settings → General**, click the hotkey field, and press the new combination. At least one of Ctrl, Alt, Shift, or Win is required. If Windows rejects the combination because another application already owns it, the settings window shows an error and the previous hotkey remains active. **Reset to default** restores `Ctrl+Shift+O`.

## Settings and configuration

Open **Settings...** from the tray. The window has **General**, **Appearance**, and **Telemetry** tabs. Changes are applied when you press **Save**; **Cancel** discards them. Position changes from dragging are saved immediately, without opening Settings. Dashboard colors, opacity, size, and position are edited inside the telemetry window itself and save automatically.

### General tab

| Control | Meaning |
| --- | --- |
| Position X / Y | Top-left position in device-independent pixels; **Center** computes a centered position for the current rendered size |
| Click-through | When on, mouse input passes to the game |
| Controller | **Auto (lowest connected)** or Controller 1–4 |
| Deadzone | 0–20%; default 3%; 0 disables center filtering |
| Show / hide hotkey | Global hotkey editor; requires at least one modifier |

Opacity, width, height, scale, colors, and typography moved to the **Appearance** tab in v1.2.0.

### Settings reference

| Setting | Default | Range / notes |
| --- | --- | --- |
| Overlay opacity | 85% | Stored as `Appearance.Current.OverlayOpacity` |
| Base width | 236 DIPs | 180–480 |
| Base height | 196 DIPs | 140–360 |
| Scale | 1.0 | Multiplies base size; rendered window is clamped to 180–960 × 140–720 DIPs |
| Position | bottom-right | Clamped to the virtual screen |
| Click-through | on | Off allows dragging |
| Controller | Auto | Lowest connected, or a fixed slot |
| Deadzone | 3% | 0–20% |
| Hotkey | `Ctrl+Shift+O` | Global show/hide |
| Appearance | Default | Colors, layout, per-indicator styles, profiles |
| Telemetry collection | On | Optional local sampling for the dashboard; off leaves the overlay unchanged |
| Telemetry history | 15 s | Visible graph window, 3–120 s |
| Sample interval | 20 ms | 10–200 ms; recording gate and display rate |
| Auto-save sessions | On | Write completed recordings to the sessions folder |

Invalid numeric position input is rejected with a message. Settings are normalized and clamped before saving.

### Telemetry tab

The **Telemetry** tab in Settings controls the same collection settings as the dashboard's Settings tab: **Enable telemetry collection**, **History window** (3–120 s), **Sample interval** (10–200 ms), and **Save completed recordings automatically**. Dashboard opacity, size, density, visible signals, and colors live inside the dashboard. Both places write the same `Telemetry` block in `settings.json`.

Disabling **Enable telemetry collection** clears the live history and pauses an active recording; re-enabling it resumes that recording without adding the disabled time to the session clock. The compact overlay is unaffected either way.

`settings.json` is written atomically: a temporary file is written and then moved over the existing file. If writing fails, a warning is shown once per session and the changes stay active for that session. Corrupt JSON is ignored on load and defaults are used.

## Appearance studio

Open **Settings → Appearance**. The left side contains six tabs — five editing tabs plus **Presets** — and the right side keeps a live, 1:1 preview using the same `OverlaySurface` as the real overlay. The preview uses simulated input (throttle 72%, brake 38%, steering −35%) and can be switched to the disconnected state. It is hosted in a scrollable area so base size, scale, and shadow margins visibly change; large overlays scroll instead of shrinking. The header shows the rendered window size in DIPs.

Nothing is saved until **Save**. **Cancel** discards all appearance and profile edits.

### Tabs

- **General** — overlay opacity, base width/height, scale, background opacity, border thickness, corner radius, shadow enable/opacity/blur/depth, and the disconnected-state wording and color. Empty disconnected wording draws no text.
- **Colors** — global accent, primary/secondary text, fill, indicator track, overlay background, overlay border, and shadow colors. The accent drives the steering center tick and value marker; secondary text is the optional global label color. Each color has a swatch, an ARGB hex field, and the native picker. Invalid hex blocks saving.
- **Typography** — installed Windows font family, global font size and weight, text opacity, label alignment, and master label/percentage visibility. Unknown font names are rejected; the field restores the previous valid font and shows an inline error.
- **Indicators** — independent editors for **Throttle (LT)**, **Brake (RT)**, and **Steering**: visibility, label text, label color or global label, fill/gradient/track/border/value-text colors, explicit "Use global" checkboxes, track opacity, dimensions, thickness, corner radius, style, value-text size/weight/alignment, and spacing. Per-indicator colors are preserved when "Use global" is toggled. "Match fill" copies the effective fill into the label color.
- **Layout** — horizontal or vertical orientation, content alignment, padding, spacing, indicator order (Move up/down), and per-indicator visibility. Order and visibility stay in sync with the Indicators tab.

### Presets and profiles

The **Presets** tab contains:

- Six built-in, immutable presets: **Default**, **Minimal**, **Dark**, **Light**, **High Contrast**, **Neon**.
- Custom profiles stored in `settings.json` under `Appearance.CustomProfiles`.
- **Apply**, **Save current as…**, **Rename**, **Delete**, **Restore default**, and **Import JSON / Export JSON**.

Apply a built-in preset, then use **Save current as…** to create an editable custom profile. Built-in names are reserved; saving under one automatically produces a free custom name. Saving over an existing custom profile asks for confirmation. Editing any value clears the active selection and the header shows **Active: Custom**, so Export targets the current appearance rather than a stale profile.

Profiles contain appearance values only. They never change position, click-through, controller selection, deadzone, or the hotkey. They can be moved between machines as UTF-8 JSON; imports validate the schema and profile names, and an import over an existing custom profile asks before replacing it.

Saved appearance changes apply to the real overlay immediately, without a restart. Hidden indicators collapse. In horizontal orientation the throttle and brake bars share a row while steering gets its own row; vertical orientation stacks visible indicators in the configured order.

## Telemetry dashboard

The telemetry dashboard is an optional window opened from **Tray → Telemetry dashboard...**. It is never shown at startup, and the compact overlay remains the default and works normally when the dashboard is closed or telemetry collection is disabled. It reads the same XInput frames as the overlay; it does not add a second polling loop or inspect a game.

The dashboard has five tabs:

| Tab | Purpose |
| --- | --- |
| **Live** | One unified live graph on a shared time axis and −100..+100 vertical axis: signed steering, 0–100 throttle and brake pedals rising from an emphasized zero line, and an optional combined trace. Includes value/button readouts, connection state, a signal legend, and a 3–120 s history window |
| **Sessions** | Record, pause/resume, stop, auto-save or Save As, refresh/load/delete saved sessions, and playback controls |
| **Analytics** | Pedal averages and peaks, consistency, standard deviation and range, steering magnitude and direction changes, corrections per minute, brake and simultaneous-pedal time, input variability, button presses, duration, and sample count |
| **Observations** | Up to 12 deterministic patterns with the signals involved, approximate time, and a neutral explanation |
| **Settings** | Collection, history, sample interval, maximum recording length, auto-save, opacity, density, visible signals, and colors |

### Live graph

The Live tab has a single unified graph. All signals share one horizontal time axis and one vertical axis from −100 to +100, labeled 100, 50, 0, −50, and −100 with an emphasized zero line:

- **Steering** is the left stick X axis and uses the full signed range, so it draws above and below the zero line.
- **Throttle** (LT) and **Brake** (RT) are non-negative 0–100 pedals. Both rise from the zero line into the upper half of the axis, layered over the steering trace.
- **Combined (sum)** is an optional derived trace, `min(100, throttle + brake)`, drawn on the same axis.

The graph header and its hint state this scale directly. Each signal has its own legend checkbox — **Throttle**, **Brake**, **Steering**, and **Combined (sum)** — so traces can be shown or hidden independently, and those choices persist in the dashboard settings. The history window slider changes only the visible 3–120 s span; the graph updates about 30 times per second, breaks at disconnected gaps, and skips redraws when nothing changed.

The Live tab is laid out as a compact connection/readout strip first, then the dominant unified graph, then the history slider. The compact layout is tuned for the dashboard's 760×520 minimum size; at normal sizes the graph stays dominant, and the tab does not scroll. Readouts show current throttle, brake, signed steering, and the pressed buttons (A/B/X/Y, LB/RB, Start/Back, stick clicks, and D-pad).

Throttle and brake are verified end to end: LT maps to throttle and RT to brake in the core pipeline, and the same values flow through samples, session files, playback, analytics, and the legend. Tests pin this mapping.

Displayed values are rounded; recordings and analysis keep full precision. While a recorded session is loaded, the Live tab shows playback rather than live input, and **Return to live** clears it.

### Recording and playback

1. Open **Sessions** and press **Start**. A session named `Session yyyy-MM-dd HH:mm` begins.
2. **Pause** stops accepting samples; the same button becomes **Resume**. Paused time is excluded from the recording clock.
3. **Stop** ends the session. With **Auto-save** on, it is written to the sessions folder. With auto-save off, use **Save last recording…** to choose a file.
4. Select a saved session and press **Load session** to play it. Use **Play/Pause**, **Stop**, the seek slider, and the **Speed** list (0.25×–4×). **Return to live** unloads it. A session whose first sample is at t=0 shows that sample at the graph's right edge at playhead 0, not an empty graph.

Live history is a bounded ring buffer of 12,000 samples (about 120 seconds at 100 Hz); the visible window is the separate 3–120 s history setting. Samples are recorded at the configured 10–200 ms interval (default 20 ms). Recording is bounded by **Max recording** (1–120 minutes, default 30), which maps to a sample cap clamped at 500,000; it continues while the overlay is hidden.

Disabling **Enable telemetry collection** clears the live history and pauses an active recording. Re-enabling it resumes the recording without a time jump; the disabled period is not recorded. The session list shows the name, creation time, duration, sample count, and controller. Corrupt or newer files are counted and reported without stopping the rest of the list; **Delete** removes the selected file after confirmation.

### Sessions folder and format

Saved sessions are JSON files under:

```text
%APPDATA%\GamepadOverlay\sessions
```

Each file has `format: "GamepadOverlay.Session"` and `schemaVersion: 1`, plus `name`, `createdAt`, `controllerIndex`, `sampleIntervalMilliseconds`, `durationSeconds`, and a `samples` array. Each sample uses short keys: `t` (relative seconds), `c` (connected), `lt`, `rt`, `sx`, `sy`, `rx`, `ry`, `b` (button bitmask), and `i` (controller index). The full format, example, and validation rules are in the [telemetry reference](TELEMETRY.md#session-file-format).

### Analytics and observations

Analytics and observations use the loaded session when one is present, otherwise live history. Only connected samples are analyzed, and the calculations are deterministic. Observations flag patterns such as frequent steering changes, large throttle variation, repeated simultaneous pedals, abrupt steering, and sustained input; each states what was measured and why it may be worth reviewing. They are descriptive, not coaching, and do not infer a game, vehicle, or lap.

### Dashboard customization

Open the dashboard's **Settings** tab to change opacity (0.3–1.0), layout density (0.8–1.4×), visible signals, and colors (background, surface, text, muted text, grid, throttle, brake, steering, combined). Colors use `#AARRGGBB`. Window size (760–2560 × 520–1600 DIPs) and position are remembered; **Reset size and position** restores the default centered geometry. Dashboard colors and opacity affect only the dashboard, not the compact overlay.

Dashboard settings save automatically to the `Telemetry` block of `settings.json`. Older settings files without that block receive defaults. Full details and the metric formulas are in the [telemetry reference](TELEMETRY.md).

## Where settings are stored

```text
%APPDATA%\GamepadOverlay\settings.json
```

This single file holds functional settings, the current appearance, custom profiles, the active profile name, and the `Telemetry` block. Delete it to reset everything. Settings written by older versions with top-level `Opacity`, `OverlayWidth`, and `OverlayHeight` keys are migrated into `Appearance.Current` on load; legacy keys are not written again. A missing `Telemetry` block is filled with defaults on load.

Recorded sessions are separate files under `%APPDATA%\GamepadOverlay\sessions`, so deleting `settings.json` does not delete recordings. Session files use the versioned `GamepadOverlay.Session` JSON format described in the [telemetry reference](TELEMETRY.md#session-file-format); delete that folder to remove all recordings.

Minimal example:

```json
{
  "Appearance": {
    "Current": {
      "OverlayOpacity": 0.85,
      "Width": 236,
      "Height": 196,
      "BackgroundColor": "#FF0B0E14",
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

`ControllerIndex` is `-1` for Auto or `0`–`3` for Controller 1–4. Positions are WPF device-independent units.

## Fullscreen behavior

- **Windowed** and **borderless fullscreen** games are composited by the desktop, so the topmost overlay remains visible.
- **Exclusive fullscreen** bypasses desktop composition; a normal topmost window usually cannot appear over it. Use the game's borderless or windowed mode.
- Some games and launchers deliberately hide or reposition other topmost windows.
- The app cannot draw inside a game's swap chain because it does not hook or inject. It also cannot be used as an injected overlay by anti-cheat software; it only reads XInput through the public API.

## Uninstall

- **Installer build:** use **Settings → Apps → Installed apps → GamepadOverlay → Uninstall**. Settings in `%APPDATA%\GamepadOverlay` are left in place; delete that folder to remove them.
- **Portable build:** exit the app, delete the extracted folder, and optionally delete `%APPDATA%\GamepadOverlay`.

## Related documentation

- [Telemetry dashboard](TELEMETRY.md)
- [Troubleshooting](TROUBLESHOOTING.md)
- [Building](BUILDING.md)
- [Architecture](ARCHITECTURE.md)
- [Verification status](VERIFICATION.md)
- [Back to the README](../README.md)
