using System.Windows;
using EpicInk.Core.Models;

namespace EpicInk.UI.Services;

/// <summary>Switches the application resource dictionaries between themes.</summary>
public interface IThemeService
{
    /// <summary>Applies the given theme to the running application.</summary>
    void Apply(ThemeMode theme);
}

/// <inheritdoc cref="IThemeService"/>
public sealed class ThemeService : IThemeService
{
    /// <inheritdoc />
    public void Apply(ThemeMode theme)
    {
        string source = theme == ThemeMode.Light ? "Themes/Light.xaml" : "Themes/Dark.xaml";
        var dictionary = new ResourceDictionary
        {
            Source = new Uri(source, UriKind.Relative),
        };

        // The theme dictionary is always merged at index 0 (see App.xaml).
        Application.Current.Resources.MergedDictionaries[0] = dictionary;
    }
}
