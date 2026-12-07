using System.Drawing;
using InfoTech.Settings;
using Xunit;

namespace InfoTech.Tests;

public sealed class WidgetPositioningTests
{
    [Fact]
    public void RelativePosition_IsPreservedWhenResolutionChanges()
    {
        Rectangle previousScreen = new(0, 0, 1920, 1080);
        Rectangle resizedScreen = new(0, 0, 3840, 2160);
        Size widget = new(400, 100);

        (double relativeX, double relativeY) = WidgetPositioning.GetRelativePosition(previousScreen, widget, new Point(760, 490));
        Point restored = WidgetPositioning.GetRelativeLocation(resizedScreen, widget, relativeX, relativeY);

        Assert.Equal(new Point(1720, 1030), restored);
    }

    [Fact]
    public void TrySnapToCorner_UsesTheClosestCornerWithMargin()
    {
        Rectangle screen = new(0, 0, 1920, 1080);
        Size widget = new(300, 80);

        bool snapped = WidgetPositioning.TrySnapToCorner(screen, widget, new Point(1618, 18), out Point location, out string? anchor);

        Assert.True(snapped);
        Assert.Equal("topRight", anchor);
        Assert.Equal(new Point(1604, 16), location);
    }

    [Fact]
    public void TrySnapToCorner_LeavesFreePositionOutsideSnapDistance()
    {
        Rectangle screen = new(0, 0, 1920, 1080);
        Point requested = new(800, 420);

        bool snapped = WidgetPositioning.TrySnapToCorner(screen, new Size(300, 80), requested, out Point location, out string? anchor);

        Assert.False(snapped);
        Assert.Null(anchor);
        Assert.Equal(requested, location);
    }

    [Fact]
    public void ClampToVisibleArea_LeavesTheWidgetInsideTheScreenMargin()
    {
        Point location = WidgetPositioning.ClampToVisibleArea(new Rectangle(0, 0, 1920, 1080), new Size(300, 80), new Point(-40, -12));

        Assert.Equal(new Point(16, 16), location);
    }

    [Fact]
    public void CornerLocation_RemainsInsetAfterResolutionChanges()
    {
        Point location = WidgetPositioning.GetCornerLocation(new Rectangle(-1920, 0, 2560, 1440), new Size(300, 80), "bottomRight");

        Assert.Equal(new Point(324, 1344), location);
    }
}
