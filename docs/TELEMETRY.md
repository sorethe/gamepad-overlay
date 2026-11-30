# Telemetry dashboard

The telemetry dashboard is an optional window that graphs controller input, records and replays sessions, and summarizes measured input patterns. It is separate from the compact overlay: it never opens at startup, it is opened only from the tray, and closing it leaves the overlay running exactly as before. With telemetry collection disabled, the overlay behaves as it did before the dashboard existed.

Telemetry is local and derived only from XInput. It does not read game memory, does not hook or inject, and does not send data over the network.

- [Opening the dashboard](#opening-the-dashboard)
- [Live tab](#live-tab)
- [Recording sessions](#recording-sessions)
- [Playback](#playback)
- [Session file format](#session-file-format)
- [Analytics](#analytics)
- [Observations](#observations)
- [Customization](#customization)
- [Performance and reliability](#performance-and-reliability)
- [Limitations](#limitations)
- [Troubleshooting](#troubleshooting)
- [Related documentation](#related-documentation)

## Opening the dashboard

Right-click the tray icon and choose **Telemetry dashboard...**. The dashboard opens as a normal window with five tabs: **Live**, **Sessions**, **Analytics**, **Observations**, and **Settings**. Choosing the tray item again brings the existing window to the front instead of opening a second copy.

The dashboard is never shown during startup. The compact overlay remains the default interface; the dashboard is an inspection tool for when you want a larger view or a recording.

The dashboard works while the overlay is hidden. Controller polling continues while the dashboard is open, and also while a recording is active even if both windows are hidden. When the last consumer stops, polling stops. See [Architecture](ARCHITECTURE.md#telemetry-architecture) for the lifecycle.

## Live tab

The Live tab shows the most recent samples in one unified graph.

The tab is arranged top to bottom as a compact connection/readout strip, the dominant graph card, and then the history-window slider:

- **Readout strip** — controller connection state and status dot, the collection/playback state, and current readouts: **Throttle · LT**, **Brake · RT**, **Steering · left stick X**, and the pressed buttons.
- **Graph card** — one graph on a shared time axis and a shared −100..+100 vertical axis, with the signal legend and its header stating the scale.
- **History slider** — the visible 3–120 second span.

The layout is tuned for the dashboard's 760×520 minimum window size, with a compact readout strip and a reduced graph minimum height; at normal sizes the graph remains the dominant element. The Live tab does not wrap its content in a scroll viewer.

| Element | Behavior |
| --- | --- |
| Live graph | One unified graph shares a horizontal time axis and a vertical axis from −100 to +100, labeled 100, 50, 0, −50, and −100 with an emphasized zero line. **Steering** uses the full signed range. **Throttle** and **Brake** are non-negative 0–100 pedal values that rise from the zero line into the upper half of the axis, layered over the steering trace. The graph header and hint state this scale explicitly. |
| Combined trace | Optional derived signal: `min(100, throttle + brake)`, drawn with the other traces on the same axis. |
| Legend and signals | **Throttle**, **Brake**, **Steering**, and **Combined (sum)** checkboxes show or hide each trace independently. Visibility persists in the dashboard settings (the existing visible-signal settings) and is restored when the dashboard reopens. |
| History window | Visible graph span, 3–120 seconds; default 15 seconds. Live history is bounded to 12,000 samples (about 120 seconds at 100 Hz), and this slider only changes the visible span; record or load a session for longer analysis. |
| Value readouts | Current throttle %, brake %, signed steering %, and the pressed buttons. |
| Connection state | Controller number and live/playback/disabled state, plus a status dot. |
| Playback banner | Appears when a recorded session is loaded, with its name and position. **Return to live** clears the loaded session. |

Rendering updates on a roughly 33 ms timer (about 30 frames per second). Graph series are drawn directly with cached pens, text, and geometry, pixel-decimated per horizontal bucket, and identical frames are skipped, so a steady signal does not rebuild the view. Gaps where samples are disconnected break the trace instead of interpolating across them. The renderer itself lives in `TelemetryGraph`, and the shared axis mapping lives in `TelemetryGraphScale`, so the drawing code and its tests use one definition of the scale.

While a session is loaded for playback, the unified graph and the readouts show the session at the current playback position rather than live input. The graph redraws around the playback playhead and playback speed. Starting a new recording stops and unloads the current session.

### Trigger semantics

Throttle and brake are audited end to end rather than inferred from the graph:

1. `XInputProvider` reads LT and RT into `RawGamepadState`.
2. `OverlayModel` maps LT → throttle and RT → brake in the one place that mapping exists.
3. `App` passes the same `OverlayValues` to the overlay and to telemetry.
4. `TelemetrySample` → `SessionSample` (`lt`/`rt`) → playback → analytics, readouts, and the legend all preserve that mapping.

No reversal exists in the live pipeline. Regression tests pin this mapping from raw frame through sample, session JSON, playback, and analytics; see [Verification](VERIFICATION.md#130-telemetry-extension-unreleased).

Live history is a bounded ring buffer of 12,000 samples, roughly 120 seconds at 100 Hz; the visible window is the independent 3–120 second history setting.

Display values are rounded for readability. Recorded and analyzed values keep their full precision.

Disabling **Enable telemetry collection** clears the live history and the current readouts, and automatically pauses an active recording. Re-enabling collection resumes that recording; the disabled period is excluded from the session clock, so no time jump is introduced. The compact overlay is unaffected.

## Recording sessions

The Sessions tab records what the live tab receives.

| Action | Behavior |
| --- | --- |
| **Start** | Begins a session named `Session yyyy-MM-dd HH:mm`. Any loaded playback session is unloaded first. |
| **Pause / Resume** | Stops and restarts accepting samples. Paused time is excluded from the recorded timeline, so resuming does not create a gap. |
| **Stop** | Ends the session and returns the recorder to idle. When auto-save is on, the file is written to the sessions folder. When it is off, **Save last recording…** opens a Save As dialog. |
| **Refresh** | Re-reads the sessions folder. |
| **Load session** | Loads the selected file for playback and analysis. |
| **Delete** | Deletes the selected file after confirmation. |

Live samples are offered at the configured interval (10–200 ms, default 20 ms). The recorder accepts a sample only after that interval has elapsed; the app's polling rate does not change the recording interval. The recorded clock is session-relative and starts at zero.

Recordings are bounded by **Max recording** (1–120 minutes, default 30), which is converted to a sample cap clamped at 500,000. At the limit the recorder stops accepting samples, reports that it is full, and keeps the captured data until you stop. Disabling collection pauses an active recording instead of discarding it; re-enabling collection resumes it without adding the disabled time.

With **Save completed recordings automatically** on (the default), completed sessions are written to:

```text
%APPDATA%\GamepadOverlay\sessions
```

File names use the local creation time and a sanitized session name, for example `20261129-180412-Session-2026-11-29-18-04.json`. The file is written to a temporary name and then moved into place. **Save last recording…** writes the most recently stopped session to a path you choose.

The session list shows each file's name, local creation time, duration, sample count, and controller, and selecting an entry enables **Load session** and **Delete**. Files that cannot be read are counted and reported without stopping the list; the rest still load.

## Playback

Loading a session from the Sessions list switches the dashboard to playback:

- **Play / Pause** starts or pauses playback. Playing at the end restarts from the beginning.
- **Stop** stops playback and returns to the first sample.
- **Seek** moves to any position in the session; the unified graph and the readouts follow.
- **Return to live** unloads the session and resumes showing live history.
- **Speed** offers 0.25×, 0.5×, 1×, 2×, and 4×. Playback position advances by elapsed time multiplied by the speed.

A loaded session whose first sample is at t=0 renders that sample at the right edge of the graph at playhead 0, so a session paused at its start is visible instead of showing an empty graph.

Playback metadata shows the session name, creation time, duration, sample count, and controller. Playback does not record or modify the file. While a session is loaded, analytics and observations analyze that session instead of live history.

## Session file format

Sessions are compact UTF-8 JSON with a stable format marker and schema version. The current schema version is `1`.

| Field | Type | Meaning |
| --- | --- | --- |
| `format` | string | Always `"GamepadOverlay.Session"`. |
| `schemaVersion` | integer | `1` for this build. |
| `name` | string or null | Session name. |
| `createdAt` | ISO 8601 timestamp | Local creation time with offset. |
| `controllerIndex` | integer | Zero-based controller slot, or `-1` if unknown. |
| `sampleIntervalMilliseconds` | number | Recording interval used for the session. |
| `durationSeconds` | number | Last sample time minus first sample time. Recomputed on load. |
| `samples` | array | Recorded samples, ordered by time. |

Each sample uses short keys:

| Key | Type | Meaning |
| --- | --- | --- |
| `t` | number | Seconds relative to the start of the session. |
| `c` | boolean | Whether a controller was connected. |
| `lt` | number | Throttle (left trigger), 0–100. |
| `rt` | number | Brake (right trigger), 0–100. |
| `sx` | number | Steering (left stick X), −100 to +100. |
| `sy` | number | Left stick Y, −100 to +100. |
| `rx` | number | Right stick X, −100 to +100. |
| `ry` | number | Right stick Y, −100 to +100. |
| `b` | integer | Button bitmask using XInput values. |
| `i` | integer | Controller index for the sample, or `-1`. |

Example (indented for readability; files are written compactly):

```json
{
  "format": "GamepadOverlay.Session",
  "schemaVersion": 1,
  "name": "Session 2026-11-29 18:04",
  "createdAt": "2026-11-29T18:04:12.3456789+01:00",
  "controllerIndex": 0,
  "sampleIntervalMilliseconds": 20,
  "durationSeconds": 0.02,
  "samples": [
    {
      "t": 0.0,
      "c": true,
      "lt": 12.5,
      "rt": 0.0,
      "sx": -4.2,
      "sy": 0.0,
      "rx": 0.0,
      "ry": 0.0,
      "b": 4096,
      "i": 0
    },
    {
      "t": 0.02,
      "c": true,
      "lt": 14.1,
      "rt": 1.2,
      "sx": -3.9,
      "sy": 0.0,
      "rx": 0.0,
      "ry": 0.0,
      "b": 4096,
      "i": 0
    }
  ]
}
```

`b` uses the XInput button bits: D-pad `0x0001`–`0x0008`, Start `0x0010`, Back `0x0020`, left stick click `0x0040`, right stick click `0x0080`, LB `0x0100`, RB `0x0200`, A `0x1000`, B `0x2000`, X `0x4000`, Y `0x8000`. The value `4096` in the example is A.

### Validation

A session is rejected with a message instead of crashing when:

- The JSON is malformed, empty, not an object, or larger than 64 MB.
- `format` is missing or is not `"GamepadOverlay.Session"`.
- `schemaVersion` is missing, below `1`, or newer than the build supports.
- The `samples` array is missing or contains more than 500,000 samples.
- A sample is null, has non-finite values, has a negative time, or has times that are not monotonic.

Values inside valid samples are clamped to their documented ranges and `durationSeconds` is recomputed on load. Relative times are preserved, so sessions with a non-zero first timestamp still play from the beginning.

## Analytics

Analytics are computed from a loaded session when one is present, otherwise from live history. Only connected, finite samples participate; an empty input returns zeroed metrics rather than an error. Calculations run off the UI thread and are recalculated when the tab is opened or **Refresh** is pressed.

| Metric | Definition |
| --- | --- |
| Samples | Number of connected samples analyzed. |
| Duration | Sum of per-sample time deltas, each clamped to 0–1 second. |
| Average throttle / brake | Mean percentage over connected samples. |
| Peak throttle / brake | Highest percentage observed. |
| Throttle / brake consistency | `100 − standard deviation`, clamped to 0–100. Higher means steadier input. |
| Throttle / brake standard deviation | Population standard deviation of the percentage values. |
| Throttle / brake range | Highest minus lowest percentage. |
| Average steering magnitude | Mean of `abs(steering)` over connected samples. |
| Peak steering magnitude | Largest `abs(steering)`. |
| Steering direction changes | Sign reversals counted only after `abs(steering)` exceeds 10%. |
| Steering corrections per minute | Direction changes divided by duration in minutes; zero when duration is zero. |
| Brake duration | Summed time where brake is at least 5%. |
| Simultaneous pedal duration | Summed time where throttle and brake are both at least 5%. |
| Simultaneous pedal share | Simultaneous duration divided by total duration, as a percentage. |
| Input variability | Mean per-pair value of `(|Δthrottle| + |Δbrake| + |Δsteering|) / 3`. |
| Button presses | Samples that introduce at least one newly pressed button (rising edge). |

All percentages use the same 0–100 (or −100..+100 for steering) ranges as the unified graph.

## Observations

Observations are deterministic rules over the same connected samples. They describe what the data contains and why it may be worth reviewing; they do not guess about a game, vehicle, or driving situation. At most 12 are shown, each with a title, description, the triggering signals, an approximate time or range, and a short rationale.

| Observation | Fires when | Reports |
| --- | --- | --- |
| Frequent steering changes | At least 6 direction changes and at least 10 corrections per minute. | Change count, rate, session duration. |
| Large throttle variation | Throttle standard deviation at least 20, or throttle range at least 60. | Standard deviation, range, session duration. |
| Repeated simultaneous pedals | Throttle and brake both at least 5% for at least 5% of the session and at least 1 second total. | Total overlap time, share, number of separate intervals, first interval time. |
| Abrupt steering | Steering changes by at least 30 points between samples no more than 0.1 second apart. | Jump size, elapsed time, before/after values. |
| Sustained input | Throttle, brake, or `abs(steering)` stays at least 80% continuously for at least 3 seconds. | Start time, duration, peak values. |

Observations refresh about once per second while the Observations tab is active and can be refreshed manually. An unremarkable session shows "No notable patterns" rather than an invented finding.

## Customization

Dashboard settings are saved automatically to the `Telemetry` block of `%APPDATA%\GamepadOverlay\settings.json`. Older settings files without that block receive defaults. Settings are shared between the tray **Settings → Telemetry** tab and the dashboard's own Settings tab; changes from either place apply to the open dashboard.

| Setting | Default | Range / notes |
| --- | --- | --- |
| Enable telemetry collection | On | When off, no samples are added, live history and readouts are cleared, and an active recording is paused. Re-enabling resumes it. The overlay is unaffected. |
| History window | 15 s | 3–120 s visible graph span. |
| Sample interval | 20 ms | 10–200 ms; recording gate and displayed collection rate. |
| Max recording | 30 min | 1–120 min; capped to 500,000 samples. |
| Auto-save sessions | On | Save completed recordings to the sessions folder. |
| Dashboard opacity | 1.0 | 0.3–1.0. |
| Window width | 1000 DIPs | 760–2560; also clamped to the work area. |
| Window height | 720 DIPs | 520–1600; also clamped to the work area. |
| Layout density | 1.0× | 0.8–1.4×; scales dashboard text size. |
| Visible signals | All on | Throttle, brake, combined, steering. |
| Background | `#FF16181D` | `#AARRGGBB`. |
| Surface | `#FF22252C` | `#AARRGGBB`. |
| Text | `#FFF3F4F6` | `#AARRGGBB`. |
| Muted text | `#FF9CA3AF` | `#AARRGGBB`. |
| Grid | `#33FFFFFF` | `#AARRGGBB`, translucent. |
| Throttle | `#FF22C55E` | `#AARRGGBB`. |
| Brake | `#FFF59E0B` | `#AARRGGBB`. |
| Steering | `#FF3B82F6` | `#AARRGGBB`. |
| Combined | `#FFA855F7` | `#AARRGGBB`. |

Dashboard colors and opacity apply to the dashboard only; the compact overlay keeps its own appearance settings. Window size and position are remembered when the dashboard closes, and **Reset size and position** returns it to the default centered geometry. Settings are normalized and clamped on load.

### Settings block

The dashboard adds a `Telemetry` object to `settings.json`:

```json
{
  "Telemetry": {
    "CollectionEnabled": true,
    "ShowThrottle": true,
    "ShowBrake": true,
    "ShowSteering": true,
    "ShowCombined": true,
    "HistorySeconds": 15,
    "SampleIntervalMilliseconds": 20,
    "DashboardOpacity": 1,
    "HasDashboardPosition": false,
    "DashboardX": 0,
    "DashboardY": 0,
    "DashboardWidth": 1000,
    "DashboardHeight": 720,
    "LayoutDensity": 1,
    "BackgroundColor": "#FF16181D",
    "SurfaceColor": "#FF22252C",
    "TextColor": "#FFF3F4F6",
    "MutedTextColor": "#FF9CA3AF",
    "GridColor": "#33FFFFFF",
    "ThrottleColor": "#FF22C55E",
    "BrakeColor": "#FFF59E0B",
    "SteeringColor": "#FF3B82F6",
    "CombinedColor": "#FFA855F7",
    "AutoSaveSessions": true,
    "MaxRecordingMinutes": 30
  }
}
```

Existing settings from earlier versions are read normally; a missing `Telemetry` block is replaced with defaults.

## Performance and reliability

- **Bounded live history.** A ring buffer holds at most 12,000 samples, overwriting the oldest. At 100 Hz that is about two minutes; the visible history window is independent and can be shorter.
- **Bounded recordings.** The recorder stops at the configured duration/sample limit and never grows without bound. Session files are also limited to 500,000 samples and 64 MB on load.
- **No second polling loop.** The existing `ControllerPollService` feeds the overlay, the dashboard, and the recorder from the same frames. The dashboard never polls XInput itself.
- **Lifecycle-aware polling.** Polling runs only while the overlay is visible, the dashboard is open, or a recording is active. Hiding the overlay does not stop an active recording or an open dashboard.
- **Cheap rendering.** The dashboard ticks about 30 times per second, refreshes observations about once per second, and redraws the unified graph only when the sample window changes. Analytics run on demand or when the tab opens.
- **Off-thread I/O and analysis.** Session listing, loading, saving, analytics, and observation rules run on background tasks; results return to the UI thread.
- **Safe file handling.** Writes are atomic, corrupt sessions are skipped or reported, and invalid values are clamped rather than allowed to propagate.
- **No crash on missing data.** Disconnected samples are recorded with `c: false` and excluded from analytics; an empty unified graph shows an explicit "No data yet" message.

## Limitations

The dashboard can only describe what XInput exposes:

- Triggers (LT, RT), left stick X/Y, right stick X/Y.
- A/B/X/Y, LB/RB, Start, Back, left/right stick clicks, and the D-pad.
- Connection state, controller index, and button bitmask.

It cannot report game or vehicle state such as speed, RPM, gear, tire grip or slip, G-forces, track position, or lap times. Those values are not available from XInput and are deliberately not estimated or fabricated.

Observations are descriptive and deterministic. They are not coaching, a driving score, or a machine-learning model, and they do not claim a cause for any pattern.

## Troubleshooting

- **The dashboard does not open.** Use the tray item **Telemetry dashboard...**. If the window opened off-screen, use the dashboard's **Reset size and position** after reopening it, or reset `Telemetry` in `settings.json`.
- **Graphs stay empty.** Check that **Enable telemetry collection** is on, that a controller responds in `joy.cpl`, and that the overlay is visible or the dashboard is open. **Live** shows "No controller connected" when XInput has no device.
- **Recording stops early.** Reaching **Max recording** or the 500,000-sample cap stops acceptance; the dashboard reports that it is full. Raise the limit or interval if needed. An active recording keeps polling while the overlay is hidden.
- **A session will not load.** The file is corrupt, has a different format, or uses a newer `schemaVersion`; the dashboard shows the error and keeps the rest of the list usable.
- **Playback looks empty.** Confirm the file has samples and press **Play**. Loaded sessions show playback in the Live tab; **Return to live** goes back to live input.
- **Colors or window size do not stick.** Dashboard settings save automatically; check that `%APPDATA%\GamepadOverlay` is writable. Color fields require `#AARRGGBB` (or `#RRGGBB` / `#RGB`); invalid input is rejected.

More: [Troubleshooting — Telemetry dashboard and sessions](TROUBLESHOOTING.md#telemetry-dashboard-and-sessions).

## Related documentation

- [User guide](USER_GUIDE.md)
- [Architecture](ARCHITECTURE.md)
- [Troubleshooting](TROUBLESHOOTING.md)
- [Verification](VERIFICATION.md)
- [Back to the README](../README.md)
