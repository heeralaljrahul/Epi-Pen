using System.Globalization;
using System.Windows.Data;

namespace EpicInk.UI.Converters;

/// <summary>
/// Binds an enum (or numeric) property to a group of <c>ToggleButton</c>s: a
/// button is checked when the bound value equals its <c>ConverterParameter</c>.
/// Unchecking is ignored so the group behaves like radio buttons.
/// </summary>
public sealed class EnumToBooleanConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is not null
        && parameter is string name
        && string.Equals(System.Convert.ToString(value, CultureInfo.InvariantCulture), name, StringComparison.Ordinal);

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is true && parameter is string name)
        {
            return targetType.IsEnum
                ? Enum.Parse(targetType, name)
                : System.Convert.ChangeType(name, targetType, CultureInfo.InvariantCulture);
        }

        return Binding.DoNothing;
    }
}
