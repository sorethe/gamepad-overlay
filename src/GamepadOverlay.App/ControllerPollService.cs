using System.Windows.Threading;
using GamepadOverlay.Core;

namespace GamepadOverlay.App;

/// <summary>
/// Polls the controller on a background thread at roughly 100 Hz and forwards
/// each frame to the UI dispatcher. Polling is stopped whenever the overlay is
/// hidden, so a hidden overlay costs no CPU.
/// </summary>
internal sealed class ControllerPollService : IDisposable
{
    private const int PollIntervalMilliseconds = 10;

    private readonly IControllerProvider _provider;
    private readonly Dispatcher _dispatcher;
    private readonly ControllerTracker _tracker = new();

    private CancellationTokenSource? _cancellation;
    private Task? _loop;
    private bool _disposed;

    public ControllerPollService(IControllerProvider provider, Dispatcher dispatcher)
    {
        _provider = provider;
        _dispatcher = dispatcher;
    }

    public event Action<ControllerFrame>? FrameReceived;

    public int PreferredControllerIndex
    {
        get => _tracker.PreferredIndex;
        set => _tracker.PreferredIndex = value;
    }

    public void Start()
    {
        if (_disposed || _loop is not null)
        {
            return;
        }

        var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        _loop = Task.Run(() => PollAsync(cancellation.Token));
    }

    private async Task PollAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                ControllerFrame frame = _tracker.Update(_provider);

                if (_dispatcher.HasShutdownStarted || _dispatcher.HasShutdownFinished)
                {
                    return;
                }

                _ = _dispatcher.BeginInvoke(
                    DispatcherPriority.Render,
                    new Action(() => FrameReceived?.Invoke(frame)));

                await Task.Delay(PollIntervalMilliseconds, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown path.
        }
    }

    public void Stop()
    {
        CancellationTokenSource? cancellation = _cancellation;
        Task? loop = _loop;
        _cancellation = null;
        _loop = null;

        if (cancellation is null)
        {
            return;
        }

        cancellation.Cancel();
        try
        {
            loop?.Wait(TimeSpan.FromMilliseconds(500));
        }
        catch (AggregateException)
        {
            // The polling loop only cancels; nothing useful to report here.
        }
        finally
        {
            cancellation.Dispose();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Stop();
    }
}
