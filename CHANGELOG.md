# Changelog

Release history for GamepadOverlay. Versions correspond to git tags; this project does not publish a changelog for commits between tags.

## 1.3.0 — unreleased

### Added

- Redesigned README with download, compatibility, quick-start, feature, and documentation sections.
- User guide, build guide, architecture overview, and troubleshooting guide under `docs/`.
- Contributor guide and this changelog.
- Visual verification is documented separately from Linux build/test results.
- Optional telemetry dashboard opened from the tray, with Live, Sessions, Analytics, Observations, and Settings tabs. It never opens at startup.
- A unified live graph on a shared time axis and shared −100..+100 vertical axis, with signed steering, non-negative 0–100 throttle/brake pedals rising from an emphasized zero line, an optional combined trace, a 3–120 second history window, value/button readouts, connection state, and independently visible signals.
- Session recording with start, pause/resume, stop, a configurable 10–200 ms sample interval, automatic saving, Save As, and a bounded recording length.
- Saved-session list, load, delete, and playback with play/pause/stop, seek, and 0.25×–4× speed.
- Versioned `GamepadOverlay.Session` JSON session format (`schemaVersion` 1) with compact sample keys, validation, and honest rejection of corrupt or newer files.
- Deterministic analytics for pedal averages/peaks, consistency, standard deviation, range, steering magnitude and changes, corrections per minute, brake and simultaneous-pedal time, input variability, button presses, duration, and sample count.
- Deterministic, descriptive observations (maximum 12) for frequent steering changes, large throttle variation, repeated simultaneous pedals, abrupt steering, and sustained input, each with supporting signals and approximate timing.
- Dashboard customization for opacity, size/position reset, layout density, visible signals, and background/surface/text/muted/grid/throttle/brake/steering/combined colors, stored as `#AARRGGBB`.
- XInput collection of digital buttons, both stick Y axes, and the right stick so telemetry sessions can record them. The compact overlay still displays the same throttle, brake, and left-stick steering.
- Telemetry reference, README/user-guide/architecture/troubleshooting coverage, and core telemetry tests.

### Changed

- Moved `VERIFICATION.md` to `docs/VERIFICATION.md` and updated references.
- Documented the v1.2.0 appearance studio, profiles, and settings migration.
- Controller polling now also runs while the telemetry dashboard is open or a recording is active, so both work with the overlay hidden. Polling still stops when no consumer needs frames.
- Disabling telemetry collection clears the live history and automatically pauses an active recording; re-enabling collection resumes it without adding the disabled time. Live history is bounded to 12,000 samples (~120 s at 100 Hz), and recordings are bounded by `MaxRecordingMinutes` with a sample cap clamped at 500,000.
- Telemetry settings are stored in an optional `Telemetry` block of `settings.json`; older files without it receive defaults. Recorded sessions are separate versioned JSON files under `%APPDATA%\GamepadOverlay\sessions`.
- The Live tab now draws one unified graph instead of separate pedal and steering graphs. Steering uses the full signed −100..+100 range; throttle and brake are 0–100 pedals rising from the shared emphasized zero line, layered over the steering trace; Combined is the derived `min(100, throttle + brake)` trace. The graph header states the scale.
- The old separate pedal/steering graphs and their `TelemetryGraphMode` switch were removed. The unified renderer keeps the 3–120 s history window, roughly 30 fps redraw, playback playhead, disconnected-gap handling, and pixel decimation.
- The Live tab hierarchy is now a compact connection/readout strip (Throttle · LT, Brake · RT, Steering · left stick X, Buttons), then the dominant unified graph, then the history slider. Legend toggles for Throttle, Brake, Steering, and Combined preserve independent signal visibility through the existing dashboard settings.
- A loaded session whose first sample is at t=0 now renders that sample at the right edge of the graph at playhead 0 instead of showing the empty-graph state. The Live layout was also tightened for the 760×520 minimum window size while keeping the graph dominant at normal sizes.
- The compact overlay remains the default and is unchanged when telemetry collection is disabled or the dashboard is closed.

### Notes

- The product and app version is 1.3.0 (unreleased); v1.2.0 remains the latest stable release.
- Telemetry covers XInput signals only. Game/vehicle data such as speed, RPM, gear, tire slip, G-forces, track position, and lap times is not available and is deliberately not fabricated. Observations are descriptive rules, not coaching or machine learning.
- No network access, hooks, injection, or game integration was added.
- Verification for this unreleased work: `dotnet build GamepadOverlay.slnx -c Release` succeeded with 0 warnings and 0 errors; `dotnet test src/GamepadOverlay.Tests/GamepadOverlay.Tests.csproj -c Release` passed 245 tests, 0 failed, 0 skipped. The WPF dashboard, recording, playback, and unified-graph rendering were not run on Windows hardware in this pass.
- Throttle/brake semantics were audited end to end: `XInputProvider` → `RawGamepadState` → `OverlayModel` (LT → throttle, RT → brake) → `OverlayValues` → `TelemetrySample` → `SessionSample` (`lt`/`rt`) → playback, analytics, readouts, and the legend. No reversal was found. Regression tests now pin the live mapping, session round-trip, playback, and analytics behavior. The unified graph's shared axis and combined-pedal derivation are covered by `TelemetryGraphScaleTests`, and its sample-window/right-edge rules by `TelemetryGraphDataTests`.

## 1.2.0 — 2026-11-29

### Added

- Appearance studio with a live 1:1 preview that uses the same overlay renderer as the real overlay.
- Appearance tabs for General, Colors, Typography, Indicators, Layout, and Presets.
- Five indicator styles: solid, gradient, line, segmented, and rounded progress.
- Global colors and typography with explicit per-indicator "Use global" inheritance.
- Per-indicator editing for visibility, label, colors, dimensions, thickness, corner radius, style, text, and spacing.
- Orientation, content alignment, padding, spacing, indicator order, visibility, scale, and drop shadow.
- Six built-in presets: Default, Minimal, Dark, Light, High Contrast, and Neon.
- Custom appearance profiles with Apply, Save current as, Rename, Delete, and Restore default.
- UTF-8 JSON profile import and export with validation and replacement confirmation.

### Changed

- The overlay renders from `Appearance.Current`; opacity, base width, and base height now live in the appearance block.
- Settings files with legacy top-level `Opacity`, `OverlayWidth`, and `OverlayHeight` keys are migrated into `Appearance.Current` on load.
- Appearance edits apply without a restart after Save.
- Profiles contain appearance only and never change position, click-through, controller, deadzone, or hotkey.

### Fixed

- Global accent and label colors are wired through the renderer.
- Appearance model scaling and studio preview polish.

## 1.0.1 — 2026-11-29

### Changed

- Swapped trigger mappings: **LT is throttle** and **RT is brake**.

## 1.0.0 — 2026-11-29

### Added

- Initial XInput overlay with throttle, brake, and left-stick steering indicators.
- Deadzone with center hysteresis, automatic or explicit controller selection, and disconnect/reconnect handling.
- Click-through overlay, tray menu, allow-dragging mode, and global show/hide hotkey.
- Settings persistence in `%APPDATA%\GamepadOverlay\settings.json`.
- Self-contained `win-x64` single-file build and portable ZIP.
- Per-user Inno Setup installer.
- GitHub Actions Windows build, test, artifact, and tagged-release pipeline.
