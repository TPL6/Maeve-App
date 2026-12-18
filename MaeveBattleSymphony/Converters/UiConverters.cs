using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using MaeveBattleSymphony.Models;

namespace MaeveBattleSymphony.Converters;

public sealed class InverseBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is bool b ? !b : true;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is bool b ? !b : false;
}

public sealed class BoolToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        bool b = value is bool flag && flag;
        if (Invert) b = !b;
        return b ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class NoteTypeToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        bool isBg = string.Equals(parameter?.ToString(), "Bg", StringComparison.OrdinalIgnoreCase);

        if (value is NoteType nt)
        {
            return nt switch
            {
                NoteType.Bass => new SolidColorBrush(ColorFromHex(isBg ? "#261B47" : "#A78BFA")),
                NoteType.Tempo => new SolidColorBrush(ColorFromHex(isBg ? "#0E303D" : "#22D3EE")),
                NoteType.Treble => new SolidColorBrush(ColorFromHex(isBg ? "#3F1B1C" : "#FB7185")),
                _ => new SolidColorBrush(ColorFromHex("#2A3045"))
            };
        }

        return new SolidColorBrush(ColorFromHex(isBg ? "#131726" : "#3A4260"));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    private static Color ColorFromHex(string hex) => (Color)ColorConverter.ConvertFromString(hex);
}

public sealed class LogCategoryToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        string hex = value is LogCategory cat
            ? cat switch
            {
                LogCategory.Note => "#38BDF8",
                LogCategory.Spell => "#C084FC",
                LogCategory.Attack => "#FBBF24",
                LogCategory.Crit => "#FB7185",
                LogCategory.Heal => "#34D399",
                LogCategory.GrandSolo => "#FDE047",
                LogCategory.Warning => "#F97316",
                _ => "#94A3B8"
            }
            : "#94A3B8";

        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class TierToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        string hex = value is int tier
            ? tier switch
            {
                1 => "#60A5FA",
                2 => "#34D399",
                3 => "#C084FC",
                4 => "#FB923C",
                5 => "#FACC15",
                _ => "#94A3B8"
            }
            : "#94A3B8";

        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class PositiveCountToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is int n && n > 0 ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
