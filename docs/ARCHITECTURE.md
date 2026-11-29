# Architecture

GamepadOverlay is split into a platform-independent core, a WPF Windows app, and xUnit tests. The app is intentionally small: polling and input mapping run in the core, while the app owns the window, XInput P/Invoke, tray icon, hotkey, and settings UI.

- [Projects](#projects)
- [Runtime data flow](#runtime-data-flow)
- [Window and rendering model](#window-and-rendering-model)
- [Appearance, profiles, and persistence](#appearance-profiles-and-persistence)
- [Settings lifecycle](#settings-lifecycle)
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
| `Appearance/*` | `OverlayAppearance`, per-indicator `IndicatorAppearance`, `RgbaColor`, layout metrics (`OverlayLayout`), validation, built-in presets, profile model and JSON |
| `AppearanceJson`, `AppSettingsJsonConverter` | Stable UTF-8 JSON for profiles and settings, including old top-level opacity/size migration |

### `src/GamepadOverlay.App` — `net10.0-windows`, WPF `WinExe`

| Component | Responsibility |
| --- | --- |
| `App.xaml.cs` | Composition root and lifecycle: load settings, create overlay, poller, tray, hotkey; apply settings; save and exit |
| `XInput/XInputProvider` | `XInputGetState` P/Invoke, loading `xinput1_4.dll` with a `xinput1_3.dll` fallback; scans four slots |
| `ControllerPollService` | Background loop every 10 ms, calls `ControllerTracker`, dispatches frames to the WPF dispatcher; stopped while hidden |
| `OverlayWindow` | Hosts `OverlaySurface`; applies appearance, opacity and size; click-through extended styles; dragging; position clamping; 16 ms display smoothing |
| `Controls/OverlaySurface` | Custom `FrameworkElement` that renders the card, indicators and text from `OverlayAppearance` and `OverlayValues`; shared by the live overlay and preview |
| `Controls/OverlaySurfaceCache` | Caches brushes, pens, typefaces and layout until appearance changes |
| `Controls/ColorField`, `SliderField` | Reusable color and numeric editors with validation |
| `SettingsWindow` | General settings plus the Appearance tab; holds a clone of settings and saves on demand |
| `Settings/AppearanceStudio` | Six-tab appearance editor (General, Colors, Typography, Indicators, Layout, Presets), 1:1 preview, custom profiles, import/export |
| `Settings/IndicatorEditor` | Per-indicator editor for throttle, brake, and steering |
| `HotkeyManager` | `RegisterHotKey` / `WM_HOTKEY` on the overlay window; re-registers on change |
| `Tray/TrayIcon` | WinForms `NotifyIcon` menu and state |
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
    end

    subgraph UI[WPF dispatcher and render thread]
        OW[OverlayWindow<br/>16 ms interpolation]
        OS[OverlaySurface]
    end

    XI --> CT
    PS --> CT
    CT -->|ControllerFrame| OM
    OM --> SP
    OM --> IN
    OM -->|OverlayValues| OW
    OW --> OS

    SET[AppSettings] -->|appearance, position, deadzone| OW
    HK[HotkeyManager] -->|show or hide| OW
    TRAY[TrayIcon] -->|show or hide, drag, settings, exit| OW
```

1. `App` loads settings, normalizes them, and creates the overlay before starting the poller.
2. `ControllerPollService` runs a background loop every 10 ms. Each iteration asks `ControllerTracker` for the selected controller and reads one `ControllerFrame` through `IControllerProvider`.
3. `OverlayModel.Update` resets steering when disconnected; otherwise it maps `LeftTrigger` to throttle, `RightTrigger` to brake, and runs `LeftThumbX` through `SteeringProcessor`.
4. The frame is dispatched to the UI thread at render priority. `OverlayWindow` stores target values and starts a 16 ms `DispatcherTimer` that approaches the target (factor 0.4) until the values settle.
5. `OverlaySurface` renders the current values using appearance-derived cached brushes and the layout resolved by `OverlayLayout`.

Polling stops when the overlay hides and restarts when it shows. Exit disposes the poller, hotkey, tray icon, and XInput library.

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

## Tests

The test project references only `GamepadOverlay.Core`. It covers:

- Trigger and stick normalization, clamping, and non-finite input.
- Deadzone boundaries, signed steering, hysteresis, disable, reset.
- `← n%`, `0%`, `n% →` formatting.
- Auto/lowest-index and explicit controller selection, disconnect/reconnect.
- LT-to-throttle and RT-to-brake mapping, disconnect reset, configurable deadzone.
- Settings defaults, normalization, hotkey repair, clone independence, JSON round-trip and legacy migration.
- Appearance defaults, explicit global inheritance, label/global-label behavior, profile serialization, validation, rename/import, and max-profile rules.
- Layout metrics, shadow margins, empty disconnected text, order and visibility.

WPF rendering, XInput calls, tray behavior, hotkey registration, file dialogs, and visual output require Windows. See [Verification](VERIFICATION.md) for the tested/unverified split.

## Design constraints

- The core must remain platform-independent so tests run on Linux and the input/appearance rules stay testable.
- No hooks, injection, process interaction, input simulation, network access, or telemetry.
- Functional settings and appearance profiles are separate: importing or applying a profile cannot move the overlay or change input behavior.
- Settings compatibility matters: new fields need defaults, normalization, and a migration path for older JSON.
- Rendering must remain cheap: per-frame updates change values only; brushes and layout are rebuilt only when appearance changes.
