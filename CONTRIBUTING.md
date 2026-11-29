# Contributing

Thanks for taking the time to improve GamepadOverlay. Bug reports, reproduction details, documentation fixes, and focused pull requests are all welcome.

## Report a bug

Open an issue: <https://github.com/sorethe/gamepad-overlay/issues/new/choose>.

Include:

- Windows version and architecture, and whether the build is installed or portable.
- App version from the release tag or the settings window.
- Controller model and connection mode (XInput, wired, dongle, Bluetooth).
- Whether the controller works in `joy.cpl` and whether LT, RT, and left-stick X respond there.
- Game and display mode (windowed, borderless, exclusive fullscreen).
- Steps to reproduce, expected behavior, actual behavior, and any error text.

For overlay or rendering issues, a screenshot or short recording is useful when you can capture one. Do not include personal information from `settings.json`; the file contains only app settings, but review it before posting.

## Request a feature

Open an issue describing the use case, not only the UI you imagine. Useful context: the controller and game, what you are trying to see, and why the current overlay does not cover it. Compatibility with XInput and the no-hook/no-injection design is a hard constraint.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). `global.json` pins `10.0.100` with `latestFeature` roll-forward.
- Windows 10/11 x64 for running and manually verifying the WPF app.
- Linux is sufficient for the core, its tests, and a cross-build of the WPF project; it cannot run the overlay.
- Inno Setup 6 only if you change the installer.

## Build and test

From the repository root:

```bash
dotnet restore GamepadOverlay.slnx
dotnet build GamepadOverlay.slnx -c Release --no-restore
dotnet test src/GamepadOverlay.Tests/GamepadOverlay.Tests.csproj -c Release --no-build
```

Publishing, the portable ZIP, the installer, and CI are described in [Building](docs/BUILDING.md).

Tests must pass locally before a pull request is reviewed. CI runs the same build and core tests on `windows-latest`; it does not perform interactive Windows verification.

## Code organization

| Path | Contents |
| --- | --- |
| `src/GamepadOverlay.Core` | Platform-independent input, settings, appearance, profile, layout, and telemetry logic (samples, bounded history, recorder, versioned session format, player, analytics, observations); no WPF or Windows references |
| `src/GamepadOverlay.App` | WPF overlay, XInput P/Invoke, polling, tray, hotkey, settings UI, telemetry dashboard and graph, session store, telemetry settings, persistence |
| `src/GamepadOverlay.Tests` | xUnit tests for the core, including telemetry samples/history, recorder, session serialization/player, analytics/observations, and telemetry settings |
| `installer` | Inno Setup script |
| `.github/workflows` | Windows build and tagged-release pipeline |
| `docs` | User, build, architecture, telemetry, troubleshooting, and verification documentation |

Keep platform-independent rules in Core so they remain testable on Linux. Put Windows-specific behavior in the app. See [Architecture](docs/ARCHITECTURE.md) for the data flow and component responsibilities.

## Style

- Match the existing code style and file organization. The app uses code-behind rather than a new MVVM framework; do not introduce a second UI convention for one feature.
- Nullable reference types are enabled. `ImplicitUsings` is disabled in the app project and enabled in Core/Tests; follow the project you are editing.
- Keep the core free of WPF, WinForms, and Windows-only APIs.
- Keep rendering per-frame work cheap. Appearance-derived brushes and layout are cached; invalidate them only when appearance changes.
- Preserve settings, profile, and session-file compatibility. New settings need safe defaults, normalization/clamping, and a migration path for older JSON. Do not change the meaning of existing keys or the profile schema without a versioned migration, and keep the session `format`/`schemaVersion` contract explicit when the format changes.
- Do not add dependencies casually. The app has no third-party runtime dependencies beyond the .NET desktop framework; tests use Microsoft.NET.Test.Sdk and xUnit.
- Do not commit `bin/`, `obj/`, `dist/`, or generated artifacts.
- Keep commits focused and use the existing prefix style when it fits: `feat:`, `fix:`, `docs:`, `chore:`, `ci:`.

## Tests

- Add or update tests in `src/GamepadOverlay.Tests` for changes to normalization, steering, formatting, controller selection, the overlay model, settings, appearance, profiles, or layout.
- Telemetry changes need core tests for samples/history, the recorder, session serialization/player, analytics/observations, and telemetry settings.
- Tests must not require a controller, a display, or Windows APIs. Use the `IControllerProvider` abstraction for input fakes.
- UI changes, XInput behavior, telemetry dashboard interactions, tray interactions, hotkey registration, and visual output cannot be fully tested on Linux. Describe how you verified them on Windows, or mark them as unverified in the pull request.

## Pull requests

- Keep the change focused; avoid unrelated refactors and formatting churn.
- Explain the user-visible behavior and any trade-offs. Link the issue when one exists.
- Update documentation under `docs/` and `CHANGELOG.md` when behavior, settings, build steps, or compatibility changes.
- Do not bump the app version as part of a normal change; versions are set for releases.
- Confirm `dotnet build` and `dotnet test` pass, and state which Windows checks you ran.
- Be explicit about anything you could not verify. Honest limitations are better than untested claims.

## License

No license file exists yet, so contributions do not come with a formal contribution license at this time. By opening a pull request you confirm that you wrote the contribution or have the right to submit it. Licensing will be clarified separately; see the [README](README.md#license).
