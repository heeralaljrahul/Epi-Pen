using System.Globalization;
using System.Windows.Data;

namespace EpicInk.UI.Converters;

/// <summary>
/// Binds an enum property to a group of <c>ToggleButton</c>s: a button is
/// checked when the bound value equals its <c>ConverterParameter</c>.
/// Unchecking is ignored so the group behaves like radio buttons.
/// </summary>
public sealed class EnumToBooleanConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is not null && parameter is string name && string.Equals(value.ToString(), name, StringComparison.Ordinal);

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is true && parameter is string name)
        {
            return Enum.Parse(targetType, name);
        }

        return Binding.DoNothing;
    }
}
