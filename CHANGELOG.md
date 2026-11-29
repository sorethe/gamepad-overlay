# Changelog

Release history for GamepadOverlay. Versions correspond to git tags; this project does not publish a changelog for commits between tags.

## Unreleased

### Added

- Redesigned README with download, compatibility, quick-start, feature, and documentation sections.
- User guide, build guide, architecture overview, and troubleshooting guide under `docs/`.
- Contributor guide and this changelog.
- Visual verification is documented separately from Linux build/test results.

### Changed

- Moved `VERIFICATION.md` to `docs/VERIFICATION.md` and updated references.
- Documented the v1.2.0 appearance studio, profiles, and settings migration.

No application behavior, settings format, or release artifact changed in this documentation pass.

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
