# Screenshot capture guide

No screenshots have been captured yet. This Linux development host cannot run
the WPF application or XInput, so every image in this folder must come from a
real Windows session. Do not add mock-ups, recreated windows, staged scenes, or
images borrowed from another project as placeholders.

## Required captures

Capture the release build (`v1.2.0` or newer) at 100% display scaling with a
real XInput controller connected and the overlay running.

| File | Scene | Suggested size |
| --- | --- | --- |
| `overlay-in-game.png` | The overlay visible over a running game, with live throttle, brake, and steering values. | Full screen at the game's native resolution, normally 1920×1080 or 2560×1440. |
| `settings-general.png` | The Settings window on the General tab, with default or clearly described settings. | At least 1140×760 (the window's default size); 1280×860 including a small margin is fine. |
| `appearance-studio.png` | The Appearance studio showing the profile list and the controls being edited. | At least 1140×760; 1280×860 is fine. |
| `live-preview.png` | The overlay preview in the Appearance studio during a live edit, clearly showing the effect of a change. | Crop to the preview area plus a little surrounding UI; 960×540 to 1280×720. |

Use these filenames exactly so documentation can reference stable paths.

## Capture checklist

1. Install or run the same build that is being documented. Note the version.
2. Connect a genuine controller over the intended connection (USB, Bluetooth,
   or wireless adapter) and confirm all three indicators move.
3. For `overlay-in-game.png`, use a game you own and can legally screenshot.
   Put it in borderless windowed or windowed mode if exclusive fullscreen cannot
   be captured. Hold a repeatable input while capturing, for example part
   throttle, light brake, and a steering angle.
4. Capture with `Win+Shift+S` (Snipping Tool), `Win+G` (Game Bar), or `Alt+Print
   Screen`, and save as PNG. Prefer window capture for Settings and the
   Appearance studio.
5. Check the saved file at 100% zoom: no cursor artifacts, toast notifications,
   account names, chat overlays, or other personal information.
6. Record the Windows version, display resolution, scaling, controller model,
   connection type, and app version in the pull request that adds the images.

## What to avoid

- Do not fabricate, redraw, or "clean up" the UI in an image editor. Crop and
  redact private information only.
- Do not simulate controller input with a keyboard-to-gamepad mapper and present
  it as a real controller capture.
- Do not stage the overlay over a desktop wallpaper or an unplayed game menu and
  label it as gameplay.
- Do not upscale a small screenshot or convert it to JPEG; keep native-resolution
  PNGs.
- Do not include copyrighted game art beyond what is necessary to show the
  overlay in use, and only use a game you are entitled to capture.

## Host limitation

This repository's automation ran on Linux. The WPF app requires Windows, so no
runtime screenshots, Windows settings dialogs, or real controller sessions were
captured on this host. The images above remain an explicit manual capture task.
