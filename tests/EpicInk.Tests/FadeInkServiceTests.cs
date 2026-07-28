using EpicInk.Core.Models;
using EpicInk.Core.Services;
using EpicInk.Tests.TestDoubles;
using Xunit;

namespace EpicInk.Tests;

public sealed class FadeInkServiceTests
{
    private readonly FadeInkService _service = new();
    private readonly FakeClock _clock = new();

    private Stroke MakeStroke(TimeSpan? fadeDuration, double opacity = 1.0)
    {
        var stroke = new Stroke
        {
            Opacity = opacity,
            CreatedAtUtc = _clock.UtcNow,
            FadeDuration = fadeDuration,
        };
        stroke.AddPoint(new StrokePoint(0, 0));
        return stroke;
    }

    [Fact]
    public void NonFadingAnnotation_KeepsBaseOpacityForever()
    {
        Stroke stroke = MakeStroke(fadeDuration: null, opacity: 0.45);
        _clock.Advance(TimeSpan.FromHours(5));

        Assert.Equal(0.45, _service.GetOpacity(stroke, _clock.UtcNow));
        Assert.False(_service.IsExpired(stroke, _clock.UtcNow));
    }

    [Fact]
    public void WithinHoldPeriod_OpacityIsUnchanged()
    {
        Stroke stroke = MakeStroke(TimeSpan.FromSeconds(5));
        _clock.Advance(TimeSpan.FromSeconds(4.9));

        Assert.Equal(1.0, _service.GetOpacity(stroke, _clock.UtcNow));
        Assert.False(_service.IsExpired(stroke, _clock.UtcNow));
    }

    [Fact]
    public void HalfwayThroughFadeOut_OpacityIsHalf()
    {
        Stroke stroke = MakeStroke(TimeSpan.FromSeconds(5));
        _clock.Advance(TimeSpan.FromSeconds(5) + _service.FadeOutDuration / 2);

        Assert.Equal(0.5, _service.GetOpacity(stroke, _clock.UtcNow), precision: 3);
    }

    [Fact]
    public void AfterFadeOut_ExpiredAndFullyTransparent()
    {
        Stroke stroke = MakeStroke(TimeSpan.FromSeconds(5));
        _clock.Advance(TimeSpan.FromSeconds(5) + _service.FadeOutDuration);

        Assert.Equal(0, _service.GetOpacity(stroke, _clock.UtcNow));
        Assert.True(_service.IsExpired(stroke, _clock.UtcNow));
    }

    [Fact]
    public void FadeScalesWithBaseOpacity()
    {
        Stroke stroke = MakeStroke(TimeSpan.FromSeconds(5), opacity: 0.5);
        _clock.Advance(TimeSpan.FromSeconds(5) + _service.FadeOutDuration / 2);

        Assert.Equal(0.25, _service.GetOpacity(stroke, _clock.UtcNow), precision: 3);
    }

    [Theory]
    [InlineData(FadeMode.Disabled, null)]
    [InlineData(FadeMode.Short, 5.0)]
    [InlineData(FadeMode.Medium, 15.0)]
    [InlineData(FadeMode.Long, 30.0)]
    [InlineData(FadeMode.VeryLong, 60.0)]
    public void FadeModes_MapToDocumentedDurations(FadeMode mode, double? seconds)
    {
        TimeSpan? expected = seconds is null ? null : TimeSpan.FromSeconds(seconds.Value);
        Assert.Equal(expected, mode.GetHoldDuration());
    }
}
