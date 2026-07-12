using EpicInk.Core.Models;
using Xunit;

namespace EpicInk.Tests;

public sealed class HotkeyGestureTests
{
    [Theory]
    [InlineData("Ctrl+Shift+1", HotkeyModifiers.Control | HotkeyModifiers.Shift, "1")]
    [InlineData("ctrl+shift+l", HotkeyModifiers.Control | HotkeyModifiers.Shift, "L")]
    [InlineData("Alt+F4", HotkeyModifiers.Alt, "F4")]
    [InlineData("Win+Space", HotkeyModifiers.Win, "SPACE")]
    [InlineData("Control + Shift + Y", HotkeyModifiers.Control | HotkeyModifiers.Shift, "Y")]
    public void TryParse_AcceptsValidGestures(string text, HotkeyModifiers modifiers, string key)
    {
        Assert.True(HotkeyGesture.TryParse(text, out HotkeyGesture gesture));
        Assert.Equal(modifiers, gesture.Modifiers);
        Assert.Equal(key, gesture.Key);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Ctrl+Shift+")]
    [InlineData("Ctrl+Shift")]
    [InlineData("Foo+X")]
    public void TryParse_RejectsInvalidGestures(string? text)
    {
        Assert.False(HotkeyGesture.TryParse(text, out _));
    }

    [Fact]
    public void ToString_ProducesCanonicalForm()
    {
        HotkeyGesture gesture = HotkeyGesture.Parse("shift+ctrl+k");
        Assert.Equal("Ctrl+Shift+K", gesture.ToString());
    }

    [Fact]
    public void ToString_RoundTripsThroughParse()
    {
        HotkeyGesture original = HotkeyGesture.Parse("Ctrl+Alt+F5");
        Assert.True(HotkeyGesture.TryParse(original.ToString(), out HotkeyGesture reparsed));
        Assert.Equal(original, reparsed);
    }
}
