# Architecture

GamepadOverlay is split into a platform-independent core, a WPF Windows app, and xUnit tests. The app is intentionally small: polling and input mapping run in the core, while the app owns the window, XInput P/Invoke, tray icon, hotkey, and settings UI.

- [Projects](#projects)
- [Runtime data flow](#runtime-data-flow)
- [Window and rendering model](#window-and-rendering-model)
- [Appearance, profiles, and persistence](#appearance-profiles-and-persistence)
- [Settings lifecycle](#settings-lifecycle)
- [Telemetry architecture](#telemetry-architecture)
- [Tests](#tests)
- [Design constraints](#design-constraints)

## Projects

### `src/GamepadOverlay.Core` — `net10.0`

No WPF or Windows references; builds and tests on Linux.

| Component | Responsibility |
| --- | --- |
| `InputNormalization` | Raw XInput values to display percentages: trigger `0–255 → 0–100`, signed stick X `→ −100..100`, clamping and non-finite handling |
| `SteeringProcessor` | Configurable deadzone and 1-point center hysteresis; rescales the engaged range |
| `OverlayModel` | One controller frame to `OverlayValues`; the single place where **LT = throttle, RT = brake**, and steering processing are applied |
| `ControllerTracker` | Auto selection of the lowest connected index, explicit slot selection, disconnect/reconnect behavior |
| `ValueFormat` | Culture-independent `← 42%`, `0%`, `42% →` and percentage formatting |
| `ControllerFrame`, `RawGamepadState`, `IControllerProvider` | Platform-neutral input contracts; providers return an empty set instead of throwing |
| `AppSettings`, `HotkeyConfig` | Functional settings model, normalization, clamping, legacy migration |
| `Telemetry/TelemetrySample` | Immutable normalized sample mapped from one `ControllerFrame` and `OverlayValues`; disconnected samples carry `Connected = false` |
| `Telemetry/TelemetryGraphScale` | Shared −100..+100 axis mapping for the unified live graph: clamping, zero-line fraction, and the derived combined-pedal value (`min(100, throttle + brake)`) |
| `Telemetry/TelemetryGraphData` | Pure live-graph window rules: whether a connected sample falls inside the window and its 0–1 window fraction; a zero end time is valid so a session starting at t=0 renders its first sample at the right edge |
| `Telemetry/TelemetryHistory` | Bounded ring buffer (12,000 by default) with whole-buffer and time-window snapshots |
| `Telemetry/TelemetrySettings` | Persisted dashboard/recording settings, constants, and normalization |
| `Telemetry/SessionRecorder`, `RecordingState` | Bounded, interval-gated recording with pause/resume and a session-relative clock; feeds samples, never polls |
| `Telemetry/SessionDocument`, `SessionSerializer` | Versioned `GamepadOverlay.Session` model and JSON with validation, sample limits, and short keys |
| `Telemetry/SessionPlayer` | Deterministic playback: load, play/pause/stop, seek, speed, nearest-sample lookup |
| `Telemetry/TelemetryAnalytics`, `TelemetryStatistics` | Pure per-session statistics over connected samples |
| `Telemetry/TelemetryObservations`, `TelemetryObservation` | Deterministic pattern rules (maximum 12) with signals, time range, and rationale |
| `GamepadButtons` | Platform-neutral XInput button bit flags used by samples and sessions |
| `Appearance/*` | `OverlayAppearance`, per-indicator `IndicatorAppearance`, `RgbaColor`, layout metrics (`OverlayLayout`), validation, built-in presets, profile model and JSON |
| `AppearanceJson`, `AppSettingsJsonConverter` | Stable UTF-8 JSON for profiles and settings, including old top-level opacity/size migration and the optional `Telemetry` block |

### `src/GamepadOverlay.App` — `net10.0-windows`, WPF `WinExe`

| Component | Responsibility |
| --- | --- |
| `App.xaml.cs` | Composition root and lifecycle: load settings, create overlay, poller, tray, hotkey, telemetry service; feed frames; apply settings; save and exit |
| `XInput/XInputProvider` | `XInputGetState` P/Invoke, loading `xinput1_4.dll` with a `xinput1_3.dll` fallback; scans four slots and reads triggers, sticks, buttons, and connection state |
| `ControllerPollService` | Background loop every 10 ms, calls `ControllerTracker`, dispatches frames to the WPF dispatcher; runs while the overlay is visible, the dashboard is open, or a recording is active |
| `Telemetry/TelemetryService` | App-side owner of live history, recorder, player, and a snapshot of telemetry settings; adds one sample per received frame and never polls |
| `Telemetry/TelemetryWindow`, `.Tabs`, `TelemetryGraph` | Dashboard window with Live, Sessions, Analytics, Observations, and Settings tabs; the Live tab hosts one unified ~30 fps graph renderer on a shared time axis and −100..+100 vertical axis (signed steering, non-negative throttle/brake pedals from the zero line, optional combined trace), plus recording/playback UI and on-demand analytics |
| `Telemetry/TelemetrySessionStore` | Lists, loads, saves, and deletes session JSON under `%APPDATA%\GamepadOverlay\sessions`; skips corrupt files and writes atomically |
| `OverlayWindow` | Hosts `OverlaySurface`; applies appearance, opacity and size; click-through extended styles; dragging; position clamping; 16 ms display smoothing |
| `Controls/OverlaySurface` | Custom `FrameworkElement` that renders the card, indicators and text from `OverlayAppearance` and `OverlayValues`; shared by the live overlay and preview |
| `Controls/OverlaySurfaceCache` | Caches brushes, pens, typefaces and layout until appearance changes |
| `Controls/ColorField`, `SliderField` | Reusable color and numeric editors with validation |
| `SettingsWindow` | General, Appearance, and Telemetry tabs; holds a clone of settings and saves on demand |
| `Settings/AppearanceStudio` | Six-tab appearance editor (General, Colors, Typography, Indicators, Layout, Presets), 1:1 preview, custom profiles, import/export |
| `Settings/IndicatorEditor` | Per-indicator editor for throttle, brake, and steering |
| `HotkeyManager` | `RegisterHotKey` / `WM_HOTKEY` on the overlay window; re-registers on change |
| `Tray/TrayIcon` | WinForms `NotifyIcon` menu and state, including the telemetry dashboard item |
| `SettingsStore` | `%APPDATA%\GamepadOverlay\settings.json` load/save with atomic replace |
| `ScreenPlacement` | Bottom-right default and virtual-screen clamping |
| `Interop/NativeMethods` | Extended window style and hotkey P/Invoke |

### `src/GamepadOverlay.Tests` — `net10.0`

xUnit tests for the core: normalization, steering, formatting, tracker selection, overlay model mapping, settings normalization/migration/JSON round-trips, appearance model and validation, profile operations, and layout metrics. The WPF project and Windows APIs are not tested by this project.

## Runtime data flow

```mermaid
flowchart LR
    subgraph Host[Windows]
        XI[XInputProvider<br/>xinput1_4.dll, fallback xinput1_3.dll]
    end

    subgraph Background[Background thread, about 100 Hz]
        PS[ControllerPollService]
        CT[ControllerTracker]
    end

    subgraph Core[GamepadOverlay.Core]
        OM[OverlayModel]
        SP[SteeringProcessor]
        IN[InputNormalization]
        TS[TelemetrySample]
        TH[TelemetryHistory<br/>bounded ring buffer]
        SR[SessionRecorder]
        SPL[SessionPlayer]
        AN[TelemetryAnalytics<br/>TelemetryObservations]
    end

    subgraph UI[WPF dispatcher and render thread]
        OW[OverlayWindow<br/>16 ms interpolation]
        OS[OverlaySurface]
        TSVC[TelemetryService]
        TW[TelemetryWindow<br/>about 30 fps]
        STORE[TelemetrySessionStore<br/>JSON files]
    end

    XI --> CT
    PS --> CT
    CT -->|ControllerFrame| OM
    OM --> SP
    OM --> IN
    OM -->|OverlayValues| OW
    OW --> OS

    CT -->|ControllerFrame| TS
    OM -->|OverlayValues| TS
    TS --> TSVC
    TSVC --> TH
    TSVC --> SR
    SR -->|SessionDocument| STORE
    STORE -->|SessionDocument| SPL
    SPL --> TSVC
    TH -->|history window| TW
    TSVC -->|live samples| TW
    TW -->|samples| AN
    AN -->|metrics, observations| TW

    SET[AppSettings] -->|appearance, position, deadzone| OW
    SET -->|Telemetry block| TSVC
    HK[HotkeyManager] -->|show or hide| OW
    TRAY[TrayIcon] -->|show or hide, drag, settings, exit| OW
    TRAY -->|open dashboard| TW
    TW -->|recording state, settings| TSVC
```

1. `App` loads settings, normalizes them, and creates the overlay before starting the poller.
2. `ControllerPollService` runs a background loop every 10 ms. Each iteration asks `ControllerTracker` for the selected controller and reads one `ControllerFrame` through `IControllerProvider`.
3. `OverlayModel.Update` resets steering when disconnected; otherwise it maps `LeftTrigger` to throttle, `RightTrigger` to brake, and runs `LeftThumbX` through `SteeringProcessor`.
4. The frame is dispatched to the UI thread at render priority. `OverlayWindow` stores target values and starts a 16 ms `DispatcherTimer` that approaches the target (factor 0.4) until the values settle.
5. `OverlaySurface` renders the current values using appearance-derived cached brushes and the layout resolved by `OverlayLayout`.
6. When telemetry collection is enabled, the same dispatched frame and `OverlayValues` produce one `TelemetrySample`. `TelemetryService` appends it to the bounded history and, while recording, offers it to the recorder.
7. The dashboard reads history or the loaded playback session, redraws its unified graph on its own ~30 fps timer, and runs analytics/observation rules on demand or about once per second for observations.
8. Session files are written by `TelemetrySessionStore` on background tasks and read back into `SessionPlayer`; the dashboard never blocks the UI thread on file I/O.

Polling lifecycle: the poller runs while the overlay is visible, the dashboard is open, or a recording is not idle. It stops when none of those consumers needs frames, so hiding the overlay does not interrupt an open dashboard or an active recording. Exit disposes the poller, hotkey, tray icon, XInput library, and any open dashboard.

## Window and rendering model

- The overlay is a borderless WPF `Window` with `WS_EX_LAYERED | WS_EX_TOOLWINDOW`. Click-through adds `WS_EX_TRANSPARENT | WS_EX_NOACTIVATE`; disabling it lets the window receive mouse input for dragging.
- Window opacity comes from `OverlayAppearance.OverlayOpacity`. Content size comes from base width/height multiplied by `Scale`, clamped to the rendered window limits, with a shadow margin added when the shadow is enabled. `OverlaySurface` scales content to fit the remaining area.
- `OverlayLayout` is the single source for orientation, indicator order, visibility, label/percentage visibility, window metrics, and shadow margins. The WPF renderer consumes it rather than duplicating rules.
- Horizontal orientation places throttle and brake in one row and steering in its own row; the row containing the first visible indicator is drawn first. Vertical orientation stacks every visible indicator in order.
- Position is stored in DIPs and clamped to the virtual screen on load, drag, appearance change, and show. The default is the bottom-right of the primary work area with a 24-DIP margin.
- `PerMonitorV2` DPI awareness is declared in `app.manifest`.
- No game process is opened or modified. XInput is read through the public `XInputGetState` export.

## Appearance, profiles, and persistence

`AppSettings` is the persisted root. `Appearance` is an `AppearanceSettings` instance containing:

- `Current`: the live `OverlayAppearance`.
- `CustomProfiles`: user-created `AppearanceProfile` entries, at most 64 after normalization.
- `ActiveProfileName`: the applied built-in or custom profile, or `null` after an edit.

`OverlayAppearance` owns all visual values, including opacity, base width/height, and scale. It contains global colors and typography plus three independent `IndicatorAppearance` objects. Each indicator has explicit `UseGlobal…` flags; toggling one does not overwrite its stored color. `OverlayAppearance.Normalize` clamps ranges, repairs enum values, normalizes order, and bounds text.

Profiles are portable, appearance-only documents:

- `SchemaVersion` is `1`; imports reject newer schemas and validate the appearance payload.
- Built-in names are reserved and immutable; custom names are normalized and deduplicated.
- Applying a profile replaces `Current` and sets `ActiveProfileName`; it never changes functional settings.
- Editing in the studio clears the active profile so Export targets the current appearance.
- JSON serialization uses indented UTF-8 with string enums, matching the settings file.

`SettingsStore` writes `%APPDATA%\GamepadOverlay\settings.json` atomically: serialize to `settings.json.tmp`, then move over the target. `AppSettingsJsonConverter` writes the `Appearance` block as the single source of truth and reads legacy top-level `Opacity`, `OverlayWidth`, and `OverlayHeight` when no appearance block exists. `Normalize` runs after load and before every save.

## Settings lifecycle

```mermaid
sequenceDiagram
    participant Tray as Tray icon
    participant App as App
    participant Store as SettingsStore
    participant Win as SettingsWindow
    participant Studio as AppearanceStudio
    participant Overlay as OverlayWindow

    Tray->>App: Settings...
    App->>App: Clone AppSettings for the dialog
    App->>Win: ShowDialog with cloned AppSettings
    Win->>Studio: Load appearance working copy
    Studio-->>Win: AppearanceChanged, live preview
    Win->>App: SaveRequested with edited settings
    App->>App: Normalize, re-register hotkey, update poller
    App->>Overlay: ApplyAppearance, position, click-through
    App->>Store: Save atomically
```

Position changes from dragging bypass the dialog and save immediately. If the hotkey cannot be registered, the previous hotkey is restored and an error is returned to the dialog. If saving fails, the app warns once per session and keeps the changes active in memory.

## Telemetry architecture

Telemetry is an optional consumer of the existing input pipeline, not a second input system.

**Feed and ownership.** `App.OnFrameReceived` already receives one `ControllerFrame` and computes `OverlayValues`. When `TelemetrySettings.CollectionEnabled` is true, it creates one `TelemetrySample.From(frame, values, clock)` and hands it to `TelemetryService`. The service owns the bounded `TelemetryHistory` (12,000 samples, about 120 seconds at 100 Hz), the `SessionRecorder`, and the `SessionPlayer`; it never calls XInput. The dashboard reads the service and never polls. Disconnected frames become samples with `Connected = false` and zeroed values, so the timeline remains continuous and analytics can skip them explicitly.

When collection is disabled, `TelemetryService.ApplySettings` clears live history and the latest sample, and pauses a recording that is active. Re-enabling collection resumes that recording; because the recorder's clock advances only on accepted samples, the disabled interval is not added to the session.

**Recording.** `SessionRecorder` accepts a sample only while recording, only when the configured interval has elapsed, and only until its sample cap. The live history is bounded to 12,000 samples, about 120 seconds at 100 Hz; recordings are bounded by `MaxRecordingMinutes` (1–120) converted to a sample cap clamped at 500,000. It keeps a session-relative clock that advances only on accepted samples, so pause/resume does not create a time jump. On stop it returns a normalized `SessionDocument`. The app replaces the recorder when recording limits change and the recorder is idle.

**Persistence.** `SessionSerializer` uses its own JSON options, independent of settings JSON, and writes compact UTF-8 with the format marker and `schemaVersion = 1`. It validates the format, schema, sample count (maximum 500,000), JSON size (maximum 64 MB), finite values, non-negative times, and monotonic order before accepting a file. `TelemetrySessionStore` lists `%APPDATA%\GamepadOverlay\sessions`, skips corrupt files rather than aborting the list, writes through a temporary file and atomic move, and performs all file work on background tasks. `SessionPlayer` is driven by explicit `Advance(TimeSpan)` calls from the dashboard's render timer, which keeps playback deterministic and testable.

**Rendering and analysis.** The Live tab uses one `TelemetryGraph` on a shared time axis and a shared −100..+100 vertical axis. `TelemetryGraphScale` owns the value mapping used by both the renderer and its tests: steering is signed across the full range, while throttle and brake are non-negative 0–100 values that rise from the emphasized zero line, and the optional combined trace is `min(100, throttle + brake)`. `TelemetryGraphData` owns the sample-window rules: which connected samples are renderable and where each one falls between the window edges. A window ending at 0 is valid, so a loaded session starting at t=0 shows its first sample at the right edge instead of an empty state. The renderer caches pens, brushes, text, and clip geometry, decimates to one point per horizontal pixel bucket, breaks traces at disconnected samples, and skips identical frames.

`TelemetryAnalytics.Calculate` and `TelemetryObservations.Analyze` are pure functions over samples. They filter to connected, finite samples, clamp deltas to 0–1 second, and return zeroed metrics or an empty observation list for empty input. The dashboard runs them on background tasks and discards stale generations when the source changes.

**Settings and appearance.** `TelemetrySettings` is persisted in the `Telemetry` block through `AppSettingsJsonConverter`; a missing block gets defaults and `Normalize` clamps every bounded value. Dashboard colors and geometry are part of the same block, while the compact overlay continues to read `Appearance.Current`. Dashboard changes are debounced and saved through the same atomic settings writer.

**Bounded memory and lifecycle.** The live history ring buffer holds 12,000 samples, the recorder is capped by both `MaxRecordingMinutes` and 500,000 samples, and the unified graph renderer caches pens, brushes, text, and geometry. Polling is demand-driven: the overlay's visibility, an open dashboard, and a non-idle recorder each keep `ControllerPollService` running. None of these paths opens a network connection or reads game state.

## Tests

The test project references only `GamepadOverlay.Core`. It covers:

- Trigger and stick normalization, clamping, and non-finite input.
- Deadzone boundaries, signed steering, hysteresis, disable, reset.
- `← n%`, `0%`, `n% →` formatting.
- Auto/lowest-index and explicit controller selection, disconnect/reconnect.
- LT-to-throttle and RT-to-brake mapping, disconnect reset, configurable deadzone.
- Settings defaults, normalization, hotkey repair, clone independence, JSON round-trip and legacy migration, including the optional `Telemetry` block.
- Appearance defaults, explicit global inheritance, label/global-label behavior, profile serialization, validation, rename/import, and max-profile rules.
- Layout metrics, shadow margins, empty disconnected text, order and visibility.
- Telemetry sample normalization, frame mapping, button/right-stick capture, and disconnected samples.
- Trigger semantics pinned end to end: LT → throttle and RT → brake from the live frame through `TelemetrySample`, session JSON, playback, and analytics.
- Unified-graph scale mapping: signed steering across −100..+100, non-negative pedals above the zero line, clamping/non-finite handling, and the combined-pedal cap.
- Unified-graph window rules: zero-end windows with a t=0 sample, empty/disconnected/out-of-window sets, live tails, and left/center/right window fractions.
- History capacity, overwrite behavior, and time-window snapshots.
- Recorder interval gating, pause/resume clock behavior, sample caps, and state transitions.
- Session serialization round-trips, short keys, schema rejection, corrupt/non-monotonic/non-finite input rejection, the sample-count limit, and duration recomputation.
- Session player load, seek, speed clamping, end-of-session replay, and empty/null sessions.
- Analytics fixtures, connected-sample filtering, delta clamping, consistency, variability, and button rising edges.
- Observation thresholds, determinism, bounding, and negative cases.
- Telemetry settings defaults, clamping, clone independence, and legacy settings without a telemetry block.

WPF rendering, XInput calls, tray behavior, hotkey registration, file dialogs, and visual output require Windows. See [Verification](VERIFICATION.md) for the tested/unverified split.

## Design constraints

- The core must remain platform-independent so tests run on Linux and the input/appearance rules stay testable.
- No hooks, injection, process interaction, input simulation, or network access. Telemetry is optional, local, and limited to XInput signals.
- Telemetry must not introduce a second polling loop, game integration, or fabricated game/vehicle data. Observations are descriptive, deterministic rules, not coaching or machine learning.
- Telemetry memory is bounded: fixed-size history, capped recordings, bounded session files, and no per-sample WPF visual objects.
- Functional settings and appearance profiles are separate: importing or applying a profile cannot move the overlay or change input behavior.
- Settings compatibility matters: new fields need defaults, normalization, and a migration path for older JSON. Session compatibility is versioned through `format` and `schemaVersion`.
- Rendering must remain cheap: per-frame updates change values only; brushes and layout are rebuilt only when appearance changes.
