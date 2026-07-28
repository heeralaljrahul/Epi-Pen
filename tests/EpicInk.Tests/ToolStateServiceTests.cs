using EpicInk.Core.Models;
using EpicInk.Core.Services;
using Xunit;

namespace EpicInk.Tests;

public sealed class ToolStateServiceTests
{
    [Fact]
    public void ThicknessIsRememberedPerTool()
    {
        var state = new ToolStateService
        {
            CurrentTool = ToolType.Pen,
            CurrentThickness = 8,
        };

        state.CurrentTool = ToolType.Highlighter;
        state.CurrentThickness = 24;

        state.CurrentTool = ToolType.Pen;
        Assert.Equal(8, state.CurrentThickness);

        state.CurrentTool = ToolType.Highlighter;
        Assert.Equal(24, state.CurrentThickness);
    }

    [Fact]
    public void StateChanged_FiresOnlyOnRealChanges()
    {
        var state = new ToolStateService();
        var changes = new List<string>();
        state.StateChanged += changes.Add;

        state.CurrentTool = ToolType.Eraser;
        state.CurrentTool = ToolType.Eraser; // No-op.
        state.ColorHex = "#FF000000";
        state.InkVisible = false;

        Assert.Equal(
            [nameof(state.CurrentTool), nameof(state.ColorHex), nameof(state.InkVisible)],
            changes);
    }

    [Fact]
    public void SaveTo_And_LoadFrom_RoundTripThroughSettings()
    {
        var source = new ToolStateService
        {
            CurrentTool = ToolType.Highlighter,
            ColorHex = "#FF123456",
            FadeMode = FadeMode.Long,
            EraserSize = 40,
            TextBold = true,
        };
        source.CurrentThickness = 12;

        var settings = AppSettings.CreateDefault();
        source.SaveTo(settings);

        var restored = new ToolStateService();
        restored.LoadFrom(settings);

        // The last tool is persisted, but startup is always passive (Cursor).
        Assert.Equal(ToolType.Highlighter, settings.LastTool);
        Assert.Equal(ToolType.Cursor, restored.CurrentTool);
        Assert.Equal("#FF123456", restored.ColorHex);
        Assert.Equal(FadeMode.Long, restored.FadeMode);
        Assert.Equal(40, restored.EraserSize);
        Assert.True(restored.TextBold);
        Assert.Equal(12, restored.GetThickness(ToolType.Highlighter));
    }

    [Fact]
    public void LoadFrom_AlwaysStartsPassiveInCursorMode()
    {
        // Restoring an input-capturing tool at startup would silently swallow
        // every click on the desktop, so the app must always boot click-through.
        var settings = AppSettings.CreateDefault();
        settings.LastTool = ToolType.Highlighter;

        var state = new ToolStateService();
        state.LoadFrom(settings);

        Assert.Equal(ToolType.Cursor, state.CurrentTool);
    }
}
