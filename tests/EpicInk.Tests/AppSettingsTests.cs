using System.Text.Json;
using System.Text.Json.Serialization;
using EpicInk.Core.Models;
using Xunit;

namespace EpicInk.Tests;

public sealed class AppSettingsTests
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    [Fact]
    public void CreateDefault_HasSanePresets()
    {
        AppSettings settings = AppSettings.CreateDefault();

        Assert.Equal(16, settings.PaletteColors.Count);
        Assert.Equal(Enum.GetValues<HotkeyAction>().Length, settings.Hotkeys.Count);
        Assert.Equal("Ctrl+Shift+1", settings.GetHotkey(HotkeyAction.ToggleVisibility));
        Assert.Equal("Ctrl+Shift+3", settings.GetHotkey(HotkeyAction.SelectPen));
        Assert.Equal(ThemeMode.Dark, settings.Theme);
        Assert.True(settings.UndoHistoryDepth > 0);
    }

    [Fact]
    public void Settings_RoundTripThroughJson()
    {
        AppSettings original = AppSettings.CreateDefault();
        original.LaunchOnStartup = true;
        original.Theme = ThemeMode.Light;
        original.ToolbarPosition = new PointD(120, 340);
        original.LastTool = ToolType.Highlighter;
        original.FadeMode = FadeMode.Medium;
        original.ScreenshotFormat = ScreenshotFormat.Jpg;
        original.SetHotkey(HotkeyAction.Undo, "Ctrl+Alt+Z");

        string json = JsonSerializer.Serialize(original, Options);
        AppSettings? restored = JsonSerializer.Deserialize<AppSettings>(json, Options);

        Assert.NotNull(restored);
        Assert.True(restored.LaunchOnStartup);
        Assert.Equal(ThemeMode.Light, restored.Theme);
        Assert.Equal(new PointD(120, 340), restored.ToolbarPosition);
        Assert.Equal(ToolType.Highlighter, restored.LastTool);
        Assert.Equal(FadeMode.Medium, restored.FadeMode);
        Assert.Equal(ScreenshotFormat.Jpg, restored.ScreenshotFormat);
        Assert.Equal("Ctrl+Alt+Z", restored.GetHotkey(HotkeyAction.Undo));
        Assert.Equal(original.PaletteColors, restored.PaletteColors);
    }

    [Fact]
    public void SetHotkey_WithNullOrEmpty_RemovesBinding()
    {
        AppSettings settings = AppSettings.CreateDefault();

        settings.SetHotkey(HotkeyAction.Undo, null);

        Assert.Null(settings.GetHotkey(HotkeyAction.Undo));
    }
}
