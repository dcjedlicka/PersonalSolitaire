using System.Globalization;
using System.Windows.Data;

namespace PersonalSolitaire.Converters;

/// <summary>true ⇄ false. Used to bind the "Draw 1" radio button to <c>DrawThree</c>.</summary>
public sealed class InverseBooleanConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is not true;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => value is not true;
}
