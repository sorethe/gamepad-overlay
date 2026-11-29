using GamepadOverlay.Core;
using GamepadOverlay.Core.Appearance;
using Xunit;

namespace GamepadOverlay.Tests;

public class OverlayLayoutTests
{
    [Fact]
    public void DefaultLayout_UsesCompactHorizontalArrangement()
    {
        OverlayLayout layout = OverlayLayout.Resolve(OverlayAppearance.CreateDefault());

        Assert.Equal(236.0, layout.Window.Width);
        Assert.Equal(196.0, layout.Window.Height);
        Assert.Equal(1.0, layout.Window.ContentScale);
        Assert.False(layout.IsVertical);

        Assert.Equal(
            new[] { IndicatorKind.Throttle, IndicatorKind.Brake, IndicatorKind.Steering },
            layout.Indicators.Select(info => info.Kind));
        Assert.Equal(
            new[] { IndicatorKind.Throttle, IndicatorKind.Brake },
            layout.TriggerIndicators.Select(info => info.Kind));
        Assert.NotNull(layout.SteeringIndicator);
        Assert.Equal(IndicatorKind.Steering, layout.SteeringIndicator!.Value.Kind);
        Assert.False(layout.SteeringFirst);

        Assert.True(layout.Indicators[0].ShowLabel);
        Assert.True(layout.Indicators[0].ShowPercent);
        Assert.True(layout.Indicators[1].ShowLabel);
        Assert.False(layout.Indicators[2].ShowLabel);
        Assert.True(layout.Indicators[2].ShowPercent);
    }

    [Fact]
    public void ShadowOff_LeavesWindowMetricsUnchanged()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();
        Assert.False(appearance.ShadowEnabled);

        OverlayLayout layout = OverlayLayout.Resolve(appearance);

        Assert.Equal(236.0, layout.Window.Width);
        Assert.Equal(196.0, layout.Window.Height);
        Assert.Equal(0.0, layout.Window.ShadowMargin);
        Assert.Equal(1.0, layout.Window.ContentScale);
    }

    [Fact]
    public void ShadowOn_GrowsWindowAndReservesRoomForContent()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();
        appearance.ShadowEnabled = true;
        appearance.ShadowBlur = 12.0;
        appearance.ShadowDepth = 4.0;

        OverlayLayout layout = OverlayLayout.Resolve(appearance);

        Assert.Equal(16.0, layout.Window.ShadowMargin);
        Assert.Equal(268.0, layout.Window.Width);
        Assert.Equal(228.0, layout.Window.Height);
        Assert.Equal(1.0, layout.Window.ContentScale);
        Assert.True(
            appearance.Width * layout.Window.ContentScale <=
            layout.Window.Width - (2.0 * layout.Window.ShadowMargin));
        Assert.True(
            appearance.Height * layout.Window.ContentScale <=
            layout.Window.Height - (2.0 * layout.Window.ShadowMargin));
    }


    [Fact]
    public void MasterVisibilitySwitches_OverridePerIndicatorSettings()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();
        appearance.ShowLabels = false;
        appearance.ShowPercentages = false;

        OverlayLayout layout = OverlayLayout.Resolve(appearance);

        Assert.All(layout.Indicators, info => Assert.False(info.ShowLabel));
        Assert.All(layout.Indicators, info => Assert.False(info.ShowPercent));
    }

    [Fact]
    public void HiddenIndicators_AreOmittedAndOrderIsPreserved()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();
        appearance.Brake.Visible = false;
        appearance.IndicatorOrder = new List<IndicatorKind>
        {
            IndicatorKind.Steering,
            IndicatorKind.Throttle,
            IndicatorKind.Brake,
        };

        OverlayLayout layout = OverlayLayout.Resolve(appearance);

        Assert.Equal(
            new[] { IndicatorKind.Steering, IndicatorKind.Throttle },
            layout.Indicators.Select(info => info.Kind));
        Assert.Equal(
            new[] { IndicatorKind.Throttle },
            layout.TriggerIndicators.Select(info => info.Kind));
        Assert.True(layout.SteeringFirst);
    }

    [Fact]
    public void SteeringFirst_IsBasedOnFirstVisibleGroup()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();
        appearance.IndicatorOrder = new List<IndicatorKind>
        {
            IndicatorKind.Throttle,
            IndicatorKind.Steering,
            IndicatorKind.Brake,
        };

        OverlayLayout layout = OverlayLayout.Resolve(appearance);
        Assert.False(layout.SteeringFirst);

        appearance.IndicatorOrder = new List<IndicatorKind>
        {
            IndicatorKind.Steering,
            IndicatorKind.Brake,
            IndicatorKind.Throttle,
        };
        layout = OverlayLayout.Resolve(appearance);
        Assert.True(layout.SteeringFirst);
    }

    [Fact]
    public void VerticalOrientation_StacksVisibleIndicatorsInOrder()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();
        appearance.OverlayOrientation = OverlayOrientation.Vertical;
        appearance.Throttle.Visible = false;
        appearance.IndicatorOrder = new List<IndicatorKind>
        {
            IndicatorKind.Steering,
            IndicatorKind.Throttle,
            IndicatorKind.Brake,
        };

        OverlayLayout layout = OverlayLayout.Resolve(appearance);

        Assert.True(layout.IsVertical);
        Assert.Equal(
            new[] { IndicatorKind.Steering, IndicatorKind.Brake },
            layout.Indicators.Select(info => info.Kind));
    }

    [Fact]
    public void Scale_ChangesWindowSizeAndContentScaleWithinBounds()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();
        appearance.Scale = 2.0;

        OverlayLayout layout = OverlayLayout.Resolve(appearance);

        Assert.Equal(472.0, layout.Window.Width);
        Assert.Equal(392.0, layout.Window.Height);
        Assert.Equal(2.0, layout.Window.ContentScale, 10);

        appearance.Scale = 0.5;
        layout = OverlayLayout.Resolve(appearance);

        Assert.Equal(180.0, layout.Window.Width);
        Assert.Equal(140.0, layout.Window.Height);
        Assert.Equal(0.5, layout.Window.ContentScale, 10);
    }

    [Fact]
    public void ScaleTwoAtMaximumBase_ReachesMaximumScaledWindow()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();
        appearance.Width = OverlayAppearance.MaxWidth;
        appearance.Height = OverlayAppearance.MaxHeight;
        appearance.Scale = OverlayAppearance.MaxScale;

        OverlayLayout layout = OverlayLayout.Resolve(appearance);

        Assert.Equal(960.0, layout.Window.Width);
        Assert.Equal(720.0, layout.Window.Height);
        Assert.Equal(2.0, layout.Window.ContentScale, 10);
        Assert.Equal(
            OverlayAppearance.MaxWindowWidth,
            layout.Window.Width);
        Assert.Equal(
            OverlayAppearance.MaxWindowHeight,
            layout.Window.Height);
    }

    [Fact]
    public void ScaleHalfAtMinimumBase_KeepsMinimumWindowAndCenteredContentSize()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();
        appearance.Width = OverlayAppearance.MinWidth;
        appearance.Height = OverlayAppearance.MinHeight;
        appearance.Scale = OverlayAppearance.MinScale;

        OverlayLayout layout = OverlayLayout.Resolve(appearance);

        Assert.Equal(OverlayAppearance.MinWidth, layout.Window.Width);
        Assert.Equal(OverlayAppearance.MinHeight, layout.Window.Height);
        Assert.Equal(0.5, layout.Window.ContentScale, 10);
        Assert.True(appearance.Width * layout.Window.ContentScale <= layout.Window.Width);
        Assert.True(appearance.Height * layout.Window.ContentScale <= layout.Window.Height);
    }

    [Fact]
    public void ScaleOne_LeavesWindowAtBaseSize()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();
        appearance.Width = 300.0;
        appearance.Height = 240.0;
        appearance.Scale = 1.0;

        OverlayLayout layout = OverlayLayout.Resolve(appearance);

        Assert.Equal(300.0, layout.Window.Width);
        Assert.Equal(240.0, layout.Window.Height);
        Assert.Equal(1.0, layout.Window.ContentScale, 10);
    }

    [Fact]
    public void InvalidAndDuplicateOrderEntries_AreIgnored()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();
        appearance.IndicatorOrder = new List<IndicatorKind>
        {
            (IndicatorKind)99,
            IndicatorKind.Throttle,
            IndicatorKind.Throttle,
            IndicatorKind.Steering,
        };

        OverlayLayout layout = OverlayLayout.Resolve(appearance);

        Assert.Equal(
            new[] { IndicatorKind.Throttle, IndicatorKind.Steering },
            layout.Indicators.Select(info => info.Kind));
    }

    [Fact]
    public void NonFiniteScale_FallsBackToDefaultMetrics()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();
        appearance.Scale = double.NaN;

        OverlayLayout layout = OverlayLayout.Resolve(appearance);

        Assert.Equal(236.0, layout.Window.Width);
        Assert.Equal(196.0, layout.Window.Height);
        Assert.Equal(1.0, layout.Window.ContentScale);
    }

    [Fact]
    public void AllHiddenIndicators_StillProduceAWindow()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();
        appearance.Throttle.Visible = false;
        appearance.Brake.Visible = false;
        appearance.Steering.Visible = false;

        OverlayLayout layout = OverlayLayout.Resolve(appearance);

        Assert.Empty(layout.Indicators);
        Assert.Empty(layout.TriggerIndicators);
        Assert.Null(layout.SteeringIndicator);
        Assert.Equal(236.0, layout.Window.Width);
        Assert.Equal(196.0, layout.Window.Height);
    }

    [Fact]
    public void OverlayText_FormatsConnectedValuesAndPreservesDirection()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();
        var values = new OverlayValues(true, 0, 42.4, 7.6, -42.4);

        Assert.Equal("42%", OverlayText.Value(IndicatorKind.Throttle, values, appearance));
        Assert.Equal("8%", OverlayText.Value(IndicatorKind.Brake, values, appearance));
        Assert.Equal("← 42%", OverlayText.Value(IndicatorKind.Steering, values, appearance));

        Assert.Equal(
            "0%",
            OverlayText.Value(
                IndicatorKind.Steering,
                new OverlayValues(true, 0, 0, 0, 0),
                appearance));
        Assert.Equal(
            "42% →",
            OverlayText.Value(
                IndicatorKind.Steering,
                new OverlayValues(true, 0, 0, 0, 42.4),
                appearance));
    }

    [Fact]
    public void OverlayText_UsesConfiguredDisconnectedWording()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();

        Assert.Equal(
            "—",
            OverlayText.Value(IndicatorKind.Throttle, OverlayValues.Disconnected, appearance));
        Assert.Equal(
            "NO CONTROLLER",
            OverlayText.Value(IndicatorKind.Steering, OverlayValues.Disconnected, appearance));

        appearance.NoValueText = "not connected";
        appearance.NoControllerText = "controller offline";

        Assert.Equal(
            "not connected",
            OverlayText.Value(IndicatorKind.Brake, OverlayValues.Disconnected, appearance));
        Assert.Equal(
            "controller offline",
            OverlayText.Value(IndicatorKind.Steering, OverlayValues.Disconnected, appearance));
    }

    [Fact]
    public void Normalize_AllowsEmptyDisconnectedWordingAndBoundsLongText()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();
        appearance.NoControllerText = "   ";
        appearance.NoValueText = new string('x', OverlayAppearance.MaxStatusTextLength + 5);

        appearance.Normalize();

        Assert.Equal(string.Empty, appearance.NoControllerText);
        Assert.Equal(OverlayAppearance.MaxStatusTextLength, appearance.NoValueText.Length);

        Assert.Equal(
            string.Empty,
            OverlayText.Value(IndicatorKind.Steering, OverlayValues.Disconnected, appearance));
    }

    [Fact]
    public void DefaultAppearance_IncludesShadowColorAndDisconnectedColor()
    {
        OverlayAppearance appearance = OverlayAppearance.CreateDefault();

        Assert.Equal(RgbaColor.Parse("#FF000000"), appearance.ShadowColor);
        Assert.Equal(RgbaColor.Parse("#FFFBBF24"), appearance.DisconnectedTextColor);
        Assert.Equal("NO CONTROLLER", appearance.NoControllerText);
        Assert.Equal("—", appearance.NoValueText);
    }
}
