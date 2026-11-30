# Troubleshooting

Start with the symptom that matches. GamepadOverlay only reads XInput; if Windows cannot see the controller in `joy.cpl`, neither can the overlay.

- [Controller not detected or values do not move](#controller-not-detected-or-values-do-not-move)
- [Overlay is not visible over a game](#overlay-is-not-visible-over-a-game)
- [Cannot move the overlay](#cannot-move-the-overlay)
- [Hotkey does nothing or reports a conflict](#hotkey-does-nothing-or-reports-a-conflict)
- [Settings are not saved](#settings-are-not-saved)
- [Windows SmartScreen warning](#windows-smartscreen-warning)
- [Startup and launch](#startup-and-launch)
- [Appearance studio and preview](#appearance-studio-and-preview)
- [Profile import and export errors](#profile-import-and-export-errors)
- [Telemetry dashboard and sessions](#telemetry-dashboard-and-sessions)
- [Uninstall leaves settings behind](#uninstall-leaves-settings-behind)

## Controller not detected or values do not move

1. Open `Win+R` → `joy.cpl` → **Properties** for the controller. If sticks and triggers do not respond there, the problem is the connection or mode, not the overlay.
2. Put the controller in **XInput mode**. With a Flydigi Vader 4 Pro, use its XInput mode; DirectInput-only modes are not readable through XInput.
3. Re-seat the cable, try another USB port, or check the wireless receiver/Bluetooth pairing.
4. XInput exposes four slots. Disconnect unused virtual controllers or devices that occupy a slot.
5. If Settings pins **Controller 1–4** and that slot disconnects, the overlay deliberately shows the disconnected state instead of switching to another pad. Select **Auto** or the connected slot.
6. Confirm the selected controller is not hidden behind a launcher or remapper that exclusively grabs it.

The compact overlay displays only the Xbox-compatible XInput values it is designed for: LT, RT, and the left stick X axis. The optional telemetry dashboard records the full XInput set, including buttons, both stick Y axes, and the right stick; inputs beyond XInput are still not shown.

### Steering stays at 0% or jitters

- The deadzone is 3% by default and 0–20% is configurable. A larger deadzone ignores more center movement; set it to 0 to disable filtering.
- Once steering engages, 1 percentage point of hysteresis keeps it engaged down to `deadzone − 1%` to prevent flicker. This is expected.
- Verify the left stick X axis in `joy.cpl`; the overlay intentionally uses X, not Y.
- If the stick physically drifts, raise the deadzone slightly rather than disabling it.

## Overlay is not visible over a game

- **Use windowed or borderless fullscreen.** Exclusive fullscreen bypasses desktop composition, so a normal topmost window usually cannot appear over it.
- Check the tray item **Show overlay**; the hotkey may have hidden it.
- A game running as administrator can sit above a non-elevated topmost window. GamepadOverlay does not request elevation.
- Some games and launchers hide or reposition other topmost windows. This is outside the app's control.
- The overlay cannot draw inside a game's swap chain because it does not hook or inject. It is an external window, not an in-game overlay.
- On multi-monitor or mixed-DPI setups, the saved position is clamped to the virtual screen. If it lands on another monitor, set the position in **Settings → General** or use **Center**.

## Cannot move the overlay

Click-through is enabled by default so mouse input reaches the game.

1. Right-click the tray icon and tick **Allow dragging (disables click-through)**.
2. Drag the overlay with the left mouse button.
3. Untick the item to restore click-through, or turn **Click-through** off in **Settings → General** while arranging it.

The new position is saved immediately and clamped so the overlay cannot be left completely off-screen. If the overlay is not visible at all, use the tray icon to show it first; check the tray overflow area.

## Hotkey does nothing or reports a conflict

- The default is `Ctrl+Shift+O`, registered globally with `RegisterHotKey`. Another application may already own the combination; Windows then rejects it with "already registered".
- Open **Settings → General**, click the hotkey field, and press a new combination. At least one of Ctrl, Alt, Shift, or Win is required.
- A rejected change leaves the previous hotkey active and shows an error. **Reset to default** restores `Ctrl+Shift+O`.
- Some keyboard vendor utilities reserve combinations before Windows sees them. Try a less common combination or close the utility.
- If the hotkey could not be registered at startup, a warning is shown. Choose another combination in Settings.

## Settings are not saved

- Settings live in `%APPDATA%\GamepadOverlay\settings.json`. Confirm the account can write to `%APPDATA%\GamepadOverlay`.
- Writes are atomic: a temporary file is written, then moved over the existing file. If the write fails, a warning is shown once per session and changes stay active until exit.
- Corrupt or unreadable JSON is ignored on load; defaults are used. Delete `settings.json` to reset all settings.
- If a bad saved position or size makes the overlay hard to find, delete `settings.json` (resets everything) or use **Settings → General → Center** and **Save**.
- Position changes from dragging are saved immediately; appearance and other dialog changes are saved only when **Save** is pressed. **Cancel** discards dialog edits.

## Windows SmartScreen warning

The executables are not code-signed. SmartScreen may show "Windows protected your PC" on first launch.

1. Confirm the file came from this repository's [releases page](https://github.com/sorethe/gamepad-overlay/releases) or your own build.
2. Choose **More info → Run anyway**.

Do not disable SmartScreen or antivirus protection globally. If you prefer to avoid running an unsigned binary, build from source using [Building](BUILDING.md).

## Startup and launch

- GamepadOverlay is a tray app with no main window and no console. Look for the tray icon, including the overflow area.
- Alt+F4 on the overlay hides it; it does not exit. Use **Exit** in the tray menu to stop the app.
- Check Task Manager for `GamepadOverlay.exe`. If it is running but the overlay is hidden, use the hotkey or tray item.
- If a single-file build does not start, publish the folder-based self-contained build described in [Building](BUILDING.md#publish-a-self-contained-build) to distinguish a bundling problem from an application problem.
- The portable build needs no .NET installation; do not install a runtime as a workaround.

## Appearance studio and preview

- The preview is **simulated**: throttle 72%, brake 38%, steering −35%. It does not require a controller. Use **Preview disconnected state** to check the disconnected wording.
- The preview is 1:1 and scrollable. Large base sizes, scales, and shadow margins scroll instead of shrinking; the header shows the rendered size.
- The real overlay updates only after **Save**. **Cancel** discards appearance and profile edits.
- An unknown font family is rejected and the field restores the previous valid font with an inline message. Choose an installed font.
- Color fields accept ARGB hex. Invalid hex blocks saving and points at the field; the native color picker preserves alpha.
- Hidden indicators collapse. If an indicator seems missing, check **Layout → Visibility** and the indicator's own **Visible** setting.
- Enabling the drop shadow grows the rendered window by the shadow margin so the shadow is not clipped. This is expected; the card remains centered in the content area.
- Editing any value clears the active profile selection and shows **Active: Custom**. This is intentional so Export targets the current appearance.

## Profile import and export errors

- **"Profile JSON is invalid"** — the file is not valid JSON. Export a profile from the app and use that as a template.
- **"Profile JSON does not contain appearance settings"** — the file is not a GamepadOverlay profile, or its `Appearance` object is missing.
- **"Profile schema version N is newer than this build supports"** — the file was created by a newer version. Update the app or export a compatible profile.
- **"A profile name is required"** / name too long — profile names are trimmed and limited to 48 characters.
- **Built-in name** — built-in preset names are reserved. Import or Save As automatically creates a free custom name with a suffix.
- **"At most 64 custom profiles can be stored"** — delete an unused custom profile before importing another.
- Importing over an existing custom profile asks for confirmation. Cancelling leaves the old profile untouched.
- Profiles contain appearance only. If applying a profile does not change position, controller, deadzone, click-through, or hotkey, that is by design.

## Telemetry dashboard and sessions

The dashboard is optional and never opens at startup; it is opened only from **Tray → Telemetry dashboard...**. The compact overlay is not affected by dashboard errors. Full behavior: [Telemetry dashboard](TELEMETRY.md).

### The dashboard does not open

- Use the tray item **Telemetry dashboard...**; double-clicking the tray icon toggles the overlay, not the dashboard.
- If the window exists but is not visible, it may be behind other windows or off-screen from a saved position. Reopen it from the tray, then use **Settings → Reset size and position** inside the dashboard.
- If the dashboard still does not appear, reset its geometry by deleting the `Telemetry` object in `%APPDATA%\GamepadOverlay\settings.json` while the app is closed, or delete the file to reset all settings.
- The dashboard requires the same Windows runtime as the overlay; check that `GamepadOverlay.exe` is still running in Task Manager.

### The live graph stays empty

- Confirm **Enable telemetry collection** is on in **Settings → Telemetry** or the dashboard's Settings tab. Turning it off clears live history and pauses an active recording; turning it back on resumes recording and starts filling history again.
- The dashboard must be open or the overlay visible to poll. With the overlay hidden and the dashboard closed, polling stops by design.
- Verify the controller in `joy.cpl`. **Live** shows "No controller connected" when XInput sees no device; the overlay has the same input source.
- Check the legend checkboxes: **Throttle**, **Brake**, **Steering**, and **Combined (sum)** show or hide each trace independently, and a hidden trace is not drawn.
- The history window can be as short as 3 seconds. Let the graph fill, or widen the window.
- Disconnected samples intentionally break the trace rather than interpolating across the gap.

### A trace looks like it is on the wrong scale

The Live tab draws one unified graph on a shared −100..+100 vertical axis, labeled 100, 50, 0, −50, and −100 with an emphasized zero line:

- **Steering** is signed and uses the full range, so it crosses the zero line.
- **Throttle** and **Brake** are non-negative 0–100 pedal values that rise from the zero line into the upper half only. At rest they sit on the zero line; they never draw below it.
- **Combined (sum)** is `min(100, throttle + brake)`, so it also stays in the upper half.

A pedal trace that appears compressed is behaving as designed: its 0–100 range occupies half of the −100..+100 axis. LT is throttle and RT is brake throughout the pipeline; if the two traces appear exchanged, verify the controller in `joy.cpl` and report it, since tests pin that mapping.

### Recording stops early or saves nothing

- The recorder stops accepting samples at **Max recording** (1–120 minutes) or at the 500,000-sample cap; the dashboard reports that it is full and keeps the captured data until **Stop**. Raise the limit or the sample interval.
- Recording requires collection to be enabled. **Start** is disabled when it is off.
- With **Auto-save** off, stopping does not write a file; use **Save last recording…** afterwards.
- A recording continues while the overlay is hidden, but it does not survive exiting the app if it was never stopped and saved.
- If stops and auto-save both happen normally but the file is absent, check write access to `%APPDATA%\GamepadOverlay\sessions`.

### A saved session will not load or is skipped

- The dashboard counts unreadable files and shows the last error; the rest of the list remains usable.
- Common causes: the JSON is malformed, `format` is not `"GamepadOverlay.Session"`, `schemaVersion` is missing or newer than this build, sample times are negative or not monotonic, or the file exceeds 500,000 samples / 64 MB.
- Files from a newer app version are rejected deliberately instead of being guessed at. Update the app or export a compatible session.
- Edit a damaged file only if you can preserve the format; otherwise delete it and record again.

### Playback does not move or shows the wrong data

- Select a session and press **Load session**, then **Play**. A loaded session takes over the Live tab; **Return to live** restores live input.
- **Stop** returns playback to the start without unloading the session. **Play** at the end restarts from the beginning.
- Playback speed is 0.25×–4×; at 0.25× a long session can appear to move slowly.
- Analytics and observations use the loaded session, not live history, until you return to live. This is intentional.

### Colors, opacity, or size do not stick

- Dashboard settings save automatically to the `Telemetry` block of `%APPDATA%\GamepadOverlay\settings.json`; check that the folder is writable.
- Color fields accept `#AARRGGBB` (also `#RRGGBB` or `#RGB` for opaque colors). Invalid hex is rejected and the previous color remains.
- Window size is limited to the screen work area and to 760–2560 × 520–1600 DIPs. **Reset size and position** restores the centered default at 1000 × 720.
- Dashboard colors and opacity apply only to the dashboard. Changing them does not recolor the compact overlay; use **Settings → Appearance** for that.

## Uninstall leaves settings behind

The installer removes the program files and shortcuts but intentionally leaves `%APPDATA%\GamepadOverlay\settings.json` so reinstalling preserves your configuration. Delete that folder to remove settings and custom profiles. The portable build is removed by deleting its extracted folder.

## Still stuck

Open an issue with:

- Windows version and architecture (`winver`, `Settings → System → About`).
- Controller model and connection mode (XInput, wired/dongle/Bluetooth).
- Whether the device responds in `joy.cpl`.
- Game and display mode (windowed, borderless, exclusive fullscreen).
- Steps to reproduce and any error text shown by the app.

Use the repository's issue templates: <https://github.com/sorethe/gamepad-overlay/issues/new/choose>.
