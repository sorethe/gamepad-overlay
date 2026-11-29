using GamepadOverlay.Core;
using Xunit;

namespace GamepadOverlay.Tests;

public class ControllerTrackerTests
{
    [Fact]
    public void Auto_SelectsLowestConnectedIndex()
    {
        var provider = new FakeProvider(2, 0, 3);
        var tracker = new ControllerTracker();

        ControllerFrame frame = tracker.Update(provider);

        Assert.True(frame.Connected);
        Assert.Equal(0, frame.Index);
        Assert.Equal(provider.States[0], frame.State);
    }

    [Fact]
    public void Auto_WithNoControllers_ReturnsDisconnected()
    {
        var provider = new FakeProvider();
        var tracker = new ControllerTracker();

        ControllerFrame frame = tracker.Update(provider);

        Assert.False(frame.Connected);
        Assert.Equal(-1, frame.Index);
        Assert.Equal(default, frame.State);
    }

    [Fact]
    public void ExplicitSelection_UsesSelectedControllerEvenIfLowerIndexExists()
    {
        var provider = new FakeProvider(0, 1, 2);
        var tracker = new ControllerTracker { PreferredIndex = 2 };

        ControllerFrame frame = tracker.Update(provider);

        Assert.True(frame.Connected);
        Assert.Equal(2, frame.Index);
        Assert.Equal(provider.States[2], frame.State);
    }

    [Fact]
    public void ExplicitSelection_DisconnectAndReconnect()
    {
        var provider = new FakeProvider(0, 1);
        var tracker = new ControllerTracker { PreferredIndex = 1 };

        Assert.True(tracker.Update(provider).Connected);

        provider.Disconnect(1);
        ControllerFrame disconnected = tracker.Update(provider);
        Assert.False(disconnected.Connected);
        Assert.Equal(-1, disconnected.Index);

        // Another controller being present must not silently replace the
        // explicitly selected one.
        Assert.True(provider.States.ContainsKey(0));
        Assert.False(tracker.Update(provider).Connected);

        provider.Connect(1);
        ControllerFrame reconnected = tracker.Update(provider);
        Assert.True(reconnected.Connected);
        Assert.Equal(1, reconnected.Index);
    }

    [Fact]
    public void Auto_SwitchesWhenLowestControllerDisconnects()
    {
        var provider = new FakeProvider(0, 1);
        var tracker = new ControllerTracker();

        Assert.Equal(0, tracker.Update(provider).Index);

        provider.Disconnect(0);
        ControllerFrame next = tracker.Update(provider);
        Assert.True(next.Connected);
        Assert.Equal(1, next.Index);

        provider.Connect(0);
        Assert.Equal(0, tracker.Update(provider).Index);
    }

    [Fact]
    public void ConnectedIndexWithFailedRead_ReturnsDisconnected()
    {
        var provider = new FakeProvider(1);
        provider.FailReads = true;
        var tracker = new ControllerTracker();

        Assert.False(tracker.Update(provider).Connected);
    }

    [Fact]
    public void InvalidPreferredIndex_FallsBackToAuto()
    {
        var tracker = new ControllerTracker { PreferredIndex = -42 };
        Assert.Equal(-1, tracker.PreferredIndex);

        var provider = new FakeProvider(1);
        Assert.Equal(1, tracker.Update(provider).Index);
    }

    [Fact]
    public void ProviderOutputLongerThanBuffer_IsHandled()
    {
        var provider = new FakeProvider(Enumerable.Range(0, 40).ToArray());
        var tracker = new ControllerTracker();

        ControllerFrame frame = tracker.Update(provider);

        Assert.True(frame.Connected);
        Assert.Equal(0, frame.Index);
    }

    private sealed class FakeProvider : IControllerProvider
    {
        public FakeProvider(params int[] index)
        {
            Connected = index.ToList();
            foreach (int i in Connected)
            {
                States[i] = new RawGamepadState(
                    LeftTrigger: (byte)(10 + i),
                    RightTrigger: (byte)(20 + i),
                    LeftThumbX: (short)(i * 100),
                    LeftThumbY: 0);
            }
        }

        public List<int> Connected { get; }
        public Dictionary<int, RawGamepadState> States { get; } = new();
        public bool FailReads { get; set; }

        public int GetConnectedIndices(Span<int> destination)
        {
            int count = Math.Min(Connected.Count, destination.Length);
            Connected.Take(count).ToArray().AsSpan().CopyTo(destination);
            return count;
        }

        public bool TryReadState(int index, out RawGamepadState state)
        {
            if (FailReads || !States.TryGetValue(index, out state))
            {
                state = default;
                return false;
            }

            return true;
        }

        public void Disconnect(int index)
        {
            Connected.Remove(index);
            States.Remove(index);
        }

        public void Connect(int index)
        {
            if (!Connected.Contains(index))
            {
                Connected.Add(index);
            }

            States[index] = new RawGamepadState(10, 20, (short)(index * 100), 0);
        }
    }
}
