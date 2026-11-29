using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using GamepadOverlay.Core.Telemetry;

namespace GamepadOverlay.App.Telemetry;

public partial class TelemetryWindow
{
    public sealed record MetricRow(string Label, string Value, string Explanation);

    private sealed record AnalyticsResult(List<MetricRow> Metrics, double DurationSeconds, int SampleCount);

    public sealed record ObservationRow(
        string Title,
        string TimeLabel,
        string SignalsLabel,
        string Description,
        string WhyLabel);

    // -------------------------------------------------------------- recording

    private void OnStartRecordingClick(object sender, RoutedEventArgs e)
    {
        if (_service.Recorder.State != RecordingState.Idle)
        {
            return;
        }

        if (_service.Player.Session is not null)
        {
            _service.Player.Stop();
            _service.Player.Load(null);
            UpdatePlaybackUi();
            UpdateGraphs(force: true);
            UpdateLiveStatus();
            UpdateLiveValues();
        }

        DateTimeOffset now = DateTimeOffset.Now;
        _service.Recorder.Start(
            now,
            _service.Latest?.ControllerIndex ?? -1,
            $"Session {now:yyyy-MM-dd HH:mm}");
        _service.ResetRecorderGate();
        RecordingSaveStatusText.Text = "Recording. Stop to save the session.";
        UpdateRecorderUi();
    }

    private void OnPauseRecordingClick(object sender, RoutedEventArgs e)
    {
        if (_service.Recorder.State == RecordingState.Recording)
        {
            _service.Recorder.Pause();
        }
        else if (_service.Recorder.State == RecordingState.Paused)
        {
            _service.Recorder.Resume();
        }

        UpdateRecorderUi();
    }

    private async void OnStopRecordingClick(object sender, RoutedEventArgs e)
    {
        if (_service.Recorder.State == RecordingState.Idle)
        {
            return;
        }

        SessionDocument document = _service.Recorder.Stop();
        document.SampleIntervalMilliseconds = _service.Settings.SampleIntervalMilliseconds;
        document.Normalize();
        _lastStoppedDocument = document;

        // Settings changed while recording could not be applied then; the
        // recorder is idle now, so future recordings pick them up.
        _service.ApplySettings(_service.Settings);
        SaveLastButton.IsEnabled = document.Samples.Count > 0;
        UpdateRecorderUi();

        if (document.Samples.Count == 0)
        {
            RecordingSaveStatusText.Text = "Recording stopped; no samples were captured.";
            return;
        }

        if (!_working.AutoSaveSessions)
        {
            RecordingSaveStatusText.Text =
                $"Recording stopped with {document.Samples.Count} samples. Auto-save is off; use Save last recording.";
            return;
        }

        RecordingSaveStatusText.Text = "Saving recording…";
        (string? path, string error) =
            await Task.Run(() => TelemetrySessionStore.SaveAsync(document));
        if (path is null)
        {
            RecordingSaveStatusText.Text = $"Could not save the recording: {error}";
            return;
        }

        RecordingSaveStatusText.Text = $"Saved {System.IO.Path.GetFileName(path)}.";
        await RefreshSessionListAsync();
    }

    private void UpdateRecorderUi()
    {
        RecordingState state = _service.Recorder.State;
        RecorderStateText.Text = state switch
        {
            RecordingState.Recording => "Recording",
            RecordingState.Paused => "Paused",
            _ => "Idle",
        };

        StartRecordingButton.IsEnabled = state == RecordingState.Idle && _working.CollectionEnabled;
        PauseRecordingButton.IsEnabled = state != RecordingState.Idle;
        PauseRecordingButton.Content = state == RecordingState.Paused ? "Resume" : "Pause";
        StopRecordingButton.IsEnabled = state != RecordingState.Idle;

        RecorderElapsedText.Text = $"Elapsed {_service.Recorder.DurationSeconds:0.0} s";
        RecorderSamplesText.Text = $"{_service.Recorder.SampleCount} samples";

        if (!_working.CollectionEnabled)
        {
            RecorderHintText.Text = "Enable telemetry collection to record.";
        }
        else if (state == RecordingState.Idle)
        {
            RecorderHintText.Text = _working.AutoSaveSessions
                ? "Completed recordings save automatically to the sessions folder."
                : "Auto-save is off; use Save last recording after stopping.";
        }
        else if (_service.Recorder.IsFull)
        {
            RecorderHintText.Text = "Maximum recording length reached. Stop to save the session.";
        }
        else
        {
            RecorderHintText.Text = "Recording keeps running while the overlay is hidden.";
        }

        HeaderStatusText.Text = state switch
        {
            RecordingState.Recording => "Recording",
            RecordingState.Paused => "Recording paused",
            _ => string.Empty,
        };
    }

    private void OnRecordingStateChanged()
    {
        if (!Dispatcher.CheckAccess())
        {
            _ = Dispatcher.BeginInvoke(new Action(UpdateRecorderUi), DispatcherPriority.Background);
            return;
        }

        UpdateRecorderUi();
    }

    // ---------------------------------------------------------------- sessions

    private async Task RefreshSessionListAsync()
    {
        if (_sessionsLoading)
        {
            return;
        }

        _sessionsLoading = true;
        SessionsStatusText.Text = "Loading sessions…";
        LoadSessionButton.IsEnabled = false;
        DeleteSessionButton.IsEnabled = false;

        try
        {
            (List<SessionFileInfo> sessions, int corrupt, string? lastError) =
                await Task.Run(() => TelemetrySessionStore.ListAsync());

            _savedSessions.Clear();
            _savedSessions.AddRange(sessions);
            SessionsList.ItemsSource = null;
            SessionsList.ItemsSource = _savedSessions;

            if (corrupt > 0)
            {
                SessionsStatusText.Text =
                    $"{sessions.Count} session(s). {corrupt} file(s) could not be read" +
                    (string.IsNullOrWhiteSpace(lastError) ? "." : $": {lastError}");
            }
            else
            {
                SessionsStatusText.Text = sessions.Count == 0
                    ? "No saved sessions yet."
                    : $"{sessions.Count} saved session(s).";
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SessionsStatusText.Text = $"Could not read the sessions folder: {ex.Message}";
        }
        finally
        {
            _sessionsLoading = false;
            UpdateSavedSessionButtons();
        }
    }

    private void OnRefreshSessionsClick(object sender, RoutedEventArgs e) =>
        _ = RefreshSessionListAsync();

    private void OnSavedSessionSelectionChanged(object sender, SelectionChangedEventArgs e) =>
        UpdateSavedSessionButtons();

    private void UpdateSavedSessionButtons()
    {
        bool hasSelection = SessionsList.SelectedItem is SessionFileInfo;
        LoadSessionButton.IsEnabled = hasSelection;
        DeleteSessionButton.IsEnabled = hasSelection;
    }

    private async void OnLoadSessionClick(object sender, RoutedEventArgs e)
    {
        if (SessionsList.SelectedItem is not SessionFileInfo info)
        {
            return;
        }

        SessionsStatusText.Text = $"Loading {info.DisplayName}…";
        (SessionDocument? document, string error) =
            await Task.Run(() => TelemetrySessionStore.LoadAsync(info.FilePath));
        if (document is null)
        {
            SessionsStatusText.Text = "Could not load the selected session.";
            MessageBox.Show(
                this,
                $"Could not load the session file:\n{info.FilePath}\n\n{error}",
                "GamepadOverlay Telemetry",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        try
        {
            _service.Player.Load(document);
        }
        catch (Exception ex) when (
            ex is ArgumentException or InvalidOperationException or NotSupportedException)
        {
            SessionsStatusText.Text = "The selected session could not be played.";
            MessageBox.Show(
                this,
                $"The selected session could not be played.\n\n{ex.Message}",
                "GamepadOverlay Telemetry",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        _service.Player.Speed = SelectedSpeed();
        UpdatePlaybackUi();
        UpdateGraphs(force: true);
        UpdateLiveStatus();
        UpdateLiveValues();
        SessionsStatusText.Text = $"Loaded {info.DisplayName}.";
        RefreshAnalyticsIfActive();
    }

    private async void OnDeleteSessionClick(object sender, RoutedEventArgs e)
    {
        if (SessionsList.SelectedItem is not SessionFileInfo info)
        {
            return;
        }

        MessageBoxResult result = MessageBox.Show(
            this,
            $"Delete the saved session \"{info.DisplayName}\"?\n\n{info.FilePath}",
            "GamepadOverlay Telemetry",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        bool deleted = await Task.Run(() => TelemetrySessionStore.DeleteAsync(info.FilePath));
        SessionsStatusText.Text = deleted
            ? $"Deleted {info.DisplayName}."
            : "The session file could not be deleted.";
        await RefreshSessionListAsync();
    }

    private async void OnSaveLastRecordingClick(object sender, RoutedEventArgs e)
    {
        if (_lastStoppedDocument is null || _lastStoppedDocument.Samples.Count == 0)
        {
            RecordingSaveStatusText.Text = "Stop a recording first; there is nothing to save.";
            return;
        }

        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Save telemetry session",
            Filter = "Telemetry session (*.json)|*.json|All files (*.*)|*.*",
            DefaultExt = ".json",
            AddExtension = true,
            InitialDirectory = TelemetrySessionStore.DirectoryPath,
            FileName = $"telemetry-{DateTime.Now:yyyyMMdd-HHmmss}.json",
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            await Task.Run(() =>
                TelemetrySessionStore.SaveToPathAsync(_lastStoppedDocument, dialog.FileName));
            RecordingSaveStatusText.Text = $"Saved {System.IO.Path.GetFileName(dialog.FileName)}.";
            await RefreshSessionListAsync();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            RecordingSaveStatusText.Text = $"Could not save the recording: {ex.Message}";
            MessageBox.Show(
                this,
                $"Could not save the recording.\n\n{ex.Message}",
                "GamepadOverlay Telemetry",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    // ---------------------------------------------------------------- playback

    private void UpdatePlaybackUi()
    {
        SessionPlayer player = _service.Player;
        SessionDocument? session = player.Session;
        bool hasSession = session is not null;

        PlayPauseButton.IsEnabled = hasSession;
        StopPlaybackButton.IsEnabled = hasSession;
        ReturnToLiveSessionButton.IsEnabled = hasSession;
        SeekSlider.IsEnabled = hasSession;

        if (session is null)
        {
            PlaybackTitleText.Text = "No recorded session loaded";
            PlaybackMetadataText.Text = "Load a saved session below.";
            PlaybackTimeText.Text = "0.0 / 0.0 s";
            PlayPauseButton.Content = "Play";
            PlaybackBanner.Visibility = Visibility.Collapsed;
            return;
        }

        double duration = Math.Max(0.0, player.DurationSeconds);
        PlaybackTitleText.Text = string.IsNullOrWhiteSpace(session.Name)
            ? "Recorded session"
            : session.Name;
        string controller = session.ControllerIndex >= 0
            ? $"Controller {session.ControllerIndex + 1}"
            : "Controller unknown";
        PlaybackMetadataText.Text =
            $"Created {session.CreatedAt.ToLocalTime():yyyy-MM-dd HH:mm}  ·  " +
            $"{FormatDuration(duration)}  ·  {session.Samples.Count} samples  ·  {controller}";

        _syncingSeek = true;
        try
        {
            SeekSlider.Maximum = Math.Max(0.01, duration);
            SeekSlider.Value = Math.Clamp(player.PositionSeconds, 0.0, SeekSlider.Maximum);
        }
        finally
        {
            _syncingSeek = false;
        }

        PlaybackTimeText.Text = $"{player.PositionSeconds:0.0} / {duration:0.0} s";
        PlayPauseButton.Content = player.IsPlaying ? "Pause" : "Play";
        PlaybackBanner.Visibility = Visibility.Visible;
        PlaybackBannerText.Text = $"Playback · {PlaybackTitleText.Text} · {player.PositionSeconds:0.0}s";
    }

    private void UpdatePlaybackProgress()
    {
        SessionPlayer player = _service.Player;
        SessionDocument? session = player.Session;
        if (session is null)
        {
            return;
        }

        double duration = Math.Max(0.0, player.DurationSeconds);
        PlaybackTimeText.Text = $"{player.PositionSeconds:0.0} / {duration:0.0} s";
        PlayPauseButton.Content = player.IsPlaying ? "Pause" : "Play";
        PlaybackBannerText.Text = $"Playback · {PlaybackTitleText.Text} · {player.PositionSeconds:0.0}s";

        if (!_syncingSeek && !SeekSlider.IsMouseCaptureWithin)
        {
            _syncingSeek = true;
            try
            {
                SeekSlider.Value = Math.Clamp(player.PositionSeconds, 0.0, SeekSlider.Maximum);
            }
            finally
            {
                _syncingSeek = false;
            }
        }
    }

    private void OnPlayPauseClick(object sender, RoutedEventArgs e)
    {
        SessionPlayer player = _service.Player;
        if (player.Session is null)
        {
            return;
        }

        if (player.IsPlaying)
        {
            player.Pause();
        }
        else
        {
            if (player.PositionSeconds >= player.DurationSeconds - 0.001)
            {
                player.Seek(0.0);
            }

            player.Play();
        }

        UpdatePlaybackUi();
        UpdateGraphs();
    }

    private void OnStopPlaybackClick(object sender, RoutedEventArgs e)
    {
        SessionPlayer player = _service.Player;
        if (player.Session is null)
        {
            return;
        }

        player.Stop();
        UpdatePlaybackUi();
        UpdateGraphs();
    }

    private void OnReturnToLiveClick(object sender, RoutedEventArgs e)
    {
        SessionPlayer player = _service.Player;
        player.Stop();
        player.Load(null);
        UpdatePlaybackUi();
        UpdateGraphs(force: true);
        UpdateLiveStatus();
        UpdateLiveValues();
        RefreshAnalyticsIfActive();
    }

    private void OnSeekChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading || _syncingSeek || _service.Player.Session is null)
        {
            return;
        }

        double seconds = SeekSlider.Value;
        _service.Player.Seek(seconds);
        double duration = Math.Max(0.0, _service.Player.DurationSeconds);
        PlaybackTimeText.Text = $"{seconds:0.0} / {duration:0.0} s";
        UpdateGraphs(force: true);
    }

    private void OnSpeedChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        if (_service.Player.Session is not null)
        {
            _service.Player.Speed = SelectedSpeed();
        }
    }

    private double SelectedSpeed()
    {
        if (SpeedCombo.SelectedItem is ComboBoxItem item &&
            item.Tag is string text &&
            double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double speed))
        {
            return speed;
        }

        return 1.0;
    }

    private void RefreshAnalyticsIfActive()
    {
        if (IsTabActive("Analytics"))
        {
            _ = RefreshAnalyticsAsync();
        }
    }

    // --------------------------------------------------------------- analytics

    private void OnRefreshAnalyticsClick(object sender, RoutedEventArgs e) =>
        _ = RefreshAnalyticsAsync();

    private async Task RefreshAnalyticsAsync()
    {
        int generation = ++_analyticsGeneration;
        AnalyticsStatusText.Text = "Calculating…";

        SessionDocument? loaded = _service.Player.Session;
        IReadOnlyList<TelemetrySample> samples = loaded is null
            ? _service.History.Snapshot()
            : await Task.Run(() => MapSessionSamples(loaded));

        AnalyticsSourceText.Text = loaded is not null
            ? $"Using the loaded session · {samples.Count} samples"
            : $"Using live history · {samples.Count} samples";

        if (samples.Count == 0)
        {
            MetricsItems.ItemsSource = null;
            AnalyticsEmptyText.Visibility = Visibility.Visible;
            AnalyticsStatusText.Text = "No data";
            return;
        }

        AnalyticsResult result;
        try
        {
            result = await Task.Run(() =>
            {
                TelemetryStatistics statistics = TelemetryAnalytics.Calculate(samples);
                return new AnalyticsResult(
                    BuildMetrics(statistics),
                    statistics.DurationSeconds,
                    statistics.SampleCount);
            });
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            if (generation == _analyticsGeneration)
            {
                MetricsItems.ItemsSource = null;
                AnalyticsEmptyText.Visibility = Visibility.Visible;
                AnalyticsStatusText.Text = $"Analytics failed: {ex.Message}";
            }

            return;
        }

        if (generation != _analyticsGeneration)
        {
            return;
        }

        MetricsItems.ItemsSource = result.Metrics;
        AnalyticsEmptyText.Visibility = result.Metrics.Count == 0
            ? Visibility.Visible
            : Visibility.Collapsed;
        AnalyticsStatusText.Text = $"{result.SampleCount} samples · {FormatDuration(result.DurationSeconds)}";
    }

    private static TelemetrySample[] MapSessionSamples(SessionDocument session)
    {
        var samples = new TelemetrySample[session.Samples.Count];
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] = session.Samples[i].ToSample();
        }

        return samples;
    }

    private static List<MetricRow> BuildMetrics(TelemetryStatistics statistics)
    {
        var rows = new List<MetricRow>(24);
        Add("Samples", statistics.SampleCount.ToString(CultureInfo.CurrentCulture), "Number of samples analyzed.");
        Add("Duration", FormatDuration(statistics.DurationSeconds), "Time covered by the analyzed samples.");
        Add("Average throttle", $"{statistics.AverageThrottle:0.0}%", "Average left-trigger pressure.");
        Add("Peak throttle", $"{statistics.MaxThrottle:0.0}%", "Highest left-trigger value observed.");
        Add("Throttle consistency", $"{statistics.ThrottleConsistency:0.0}%", "Higher means more steady throttle input.");
        Add("Throttle std. dev.", $"{statistics.ThrottleStandardDeviation:0.0}", "Variation in throttle values.");
        Add("Throttle range", $"{statistics.ThrottleRange:0.0}%", "Difference between the lowest and highest throttle values.");
        Add("Average brake", $"{statistics.AverageBrake:0.0}%", "Average right-trigger pressure.");
        Add("Peak brake", $"{statistics.MaxBrake:0.0}%", "Highest right-trigger value observed.");
        Add("Brake consistency", $"{statistics.BrakeConsistency:0.0}%", "Higher means more steady brake input.");
        Add("Brake std. dev.", $"{statistics.BrakeStandardDeviation:0.0}", "Variation in brake values.");
        Add("Brake range", $"{statistics.BrakeRange:0.0}%", "Difference between the lowest and highest brake values.");
        Add("Brake time", FormatDuration(statistics.BrakeDurationSeconds), "Time spent with the brake applied.");
        Add("Both pedals", FormatDuration(statistics.SimultaneousPedalDurationSeconds), "Time both pedals were applied together.");
        Add("Both pedals share", $"{statistics.SimultaneousPedalPercent:0.0}%", "Share of recorded time with both pedals applied.");
        Add("Steering magnitude", $"{statistics.AverageSteeringMagnitude:0.0}%", "Average absolute steering value.");
        Add("Peak steering", $"{statistics.MaxSteeringMagnitude:0.0}%", "Largest absolute steering value.");
        Add("Steering changes", statistics.SteeringDirectionChanges.ToString(CultureInfo.CurrentCulture), "Times the steering direction changed.");
        Add("Corrections / min", $"{statistics.SteeringCorrectionsPerMinute:0.0}", "Steering direction changes normalized to one minute.");
        Add("Input variability", $"{statistics.InputVariability:0.0}", "Overall variation across the sampled inputs.");
        Add("Button presses", statistics.ButtonPressCount.ToString(CultureInfo.CurrentCulture), "Samples where a new digital button was pressed.");
        return rows;

        void Add(string label, string value, string explanation) =>
            rows.Add(new MetricRow(label, value, explanation));
    }

    // ------------------------------------------------------------ observations

    private void OnRefreshObservationsClick(object sender, RoutedEventArgs e) =>
        _ = RefreshObservationsAsync(showStatus: true);

    private async Task RefreshObservationsAsync(bool showStatus)
    {
        if (_observationsBusy)
        {
            return;
        }

        int generation = ++_observationGeneration;
        _observationsBusy = true;
        if (showStatus)
        {
            ObservationsStatusText.Text = "Analyzing…";
        }

        SessionDocument? loaded = _service.Player.Session;
        IReadOnlyList<TelemetrySample> samples = loaded is null
            ? _service.History.Snapshot()
            : await Task.Run(() => MapSessionSamples(loaded));

        if (samples.Count == 0)
        {
            _observationsBusy = false;
            ObservationsItems.ItemsSource = null;
            ObservationsEmptyText.Text =
                "No data yet. Enable telemetry collection or load a recorded session.";
            ObservationsEmptyText.Visibility = Visibility.Visible;
            ObservationsStatusText.Text = "No data";
            return;
        }

        IReadOnlyList<TelemetryObservation> observations;
        try
        {
            observations = await Task.Run(() =>
            {
                TelemetryStatistics statistics = TelemetryAnalytics.Calculate(samples);
                return TelemetryObservations.Analyze(samples, statistics);
            });
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _observationsBusy = false;
            if (generation == _observationGeneration)
            {
                ObservationsItems.ItemsSource = null;
                ObservationsEmptyText.Text = $"Could not analyze observations: {ex.Message}";
                ObservationsEmptyText.Visibility = Visibility.Visible;
                ObservationsStatusText.Text = "Analysis failed";
            }

            return;
        }

        if (generation != _observationGeneration)
        {
            _observationsBusy = false;
            return;
        }

        var rows = new List<ObservationRow>(observations.Count);
        foreach (TelemetryObservation observation in observations)
        {
            string timeLabel = observation.DurationSeconds > 0.05
                ? $"~{FormatDuration(observation.TimeSeconds)} – {FormatDuration(observation.TimeSeconds + observation.DurationSeconds)}"
                : $"~{FormatDuration(observation.TimeSeconds)}";
            string signals = observation.Signals is { Count: > 0 }
                ? $"Signals: {string.Join(", ", observation.Signals)}"
                : "Signals: —";
            rows.Add(new ObservationRow(
                observation.Title,
                timeLabel,
                signals,
                observation.Description,
                $"Why examine: {observation.WhyItMatters}"));
        }

        ObservationsItems.ItemsSource = rows;
        ObservationsEmptyText.Text = "No notable patterns in this data. Observations appear when repeated or sustained input is detected.";
        ObservationsEmptyText.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ObservationsStatusText.Text = rows.Count == 0
            ? "No notable patterns"
            : $"{rows.Count} observation(s) · {samples.Count} samples";
        _observationsBusy = false;
    }
}
