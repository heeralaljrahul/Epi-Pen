using EpicInk.Core.Models;
using Xunit;

namespace EpicInk.Tests;

public sealed class StrokeTests
{
    [Fact]
    public void AddPoint_DropsSamplesCloserThanOnePixel()
    {
        var stroke = new Stroke();
        Assert.True(stroke.AddPoint(new StrokePoint(10, 10)));
        Assert.False(stroke.AddPoint(new StrokePoint(10.3, 10.3)));
        Assert.True(stroke.AddPoint(new StrokePoint(12, 12)));

        Assert.Equal(2, stroke.Points.Count);
    }

    [Fact]
    public void GetBounds_IncludesThicknessPadding()
    {
        var stroke = new Stroke { Thickness = 10 };
        stroke.AddPoint(new StrokePoint(0, 0));
        stroke.AddPoint(new StrokePoint(100, 50));

        RectD bounds = stroke.GetBounds();

        Assert.Equal(-5, bounds.Left);
        Assert.Equal(-5, bounds.Top);
        Assert.Equal(105, bounds.Right);
        Assert.Equal(55, bounds.Bottom);
    }

    [Fact]
    public void GetBounds_IsCachedUntilPointsChange()
    {
        var stroke = new Stroke { Thickness = 2 };
        stroke.AddPoint(new StrokePoint(0, 0));
        stroke.AddPoint(new StrokePoint(10, 10));

        RectD first = stroke.GetBounds();
        Assert.Equal(first, stroke.GetBounds());

        stroke.AddPoint(new StrokePoint(100, 100));
        Assert.NotEqual(first, stroke.GetBounds());
    }

    [Fact]
    public void SetShapeEndPoint_ReplacesLastPoint()
    {
        var shape = new Stroke { Tool = ToolType.Line };
        shape.AddPoint(new StrokePoint(0, 0));
        shape.SetShapeEndPoint(new StrokePoint(50, 50));
        shape.SetShapeEndPoint(new StrokePoint(80, 20));

        Assert.Equal(2, shape.Points.Count);
        Assert.Equal(new StrokePoint(0, 0), shape.Points[0]);
        Assert.Equal(new StrokePoint(80, 20), shape.Points[1]);
    }

    [Fact]
    public void HitTest_LineSegment_DetectsPointsNearButNotFar()
    {
        var stroke = new Stroke { Thickness = 4 };
        stroke.AddPoint(new StrokePoint(0, 0));
        stroke.AddPoint(new StrokePoint(100, 0));

        Assert.True(stroke.HitTest(new PointD(50, 4), radius: 3));
        Assert.False(stroke.HitTest(new PointD(50, 20), radius: 3));
    }

    [Fact]
    public void HitTest_SinglePointStroke_BehavesLikeADot()
    {
        var stroke = new Stroke { Thickness = 8 };
        stroke.AddPoint(new StrokePoint(10, 10));

        Assert.True(stroke.HitTest(new PointD(13, 13), radius: 2));
        Assert.False(stroke.HitTest(new PointD(30, 30), radius: 2));
    }

    [Fact]
    public void TextAnnotation_HitTest_UsesEstimatedBounds()
    {
        var text = new TextAnnotation
        {
            Text = "Hello",
            Position = new PointD(100, 100),
            FontSize = 20,
        };

        Assert.True(text.HitTest(new PointD(110, 110), radius: 2));
        Assert.False(text.HitTest(new PointD(0, 0), radius: 2));
    }
}
