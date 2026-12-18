using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using MaeveBattleSymphony.Models;
using MaeveBattleSymphony.ViewModels;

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
                NoteType.Bass => new SolidColorBrush(ColorFromHex(isBg ? "#25143B" : "#A855F7")),
                NoteType.Tempo => new SolidColorBrush(ColorFromHex(isBg ? "#0E2E3A" : "#22D3EE")),
                NoteType.Treble => new SolidColorBrush(ColorFromHex(isBg ? "#3C1620" : "#FB7185")),
                _ => new SolidColorBrush(ColorFromHex("#2A2A40"))
            };
        }

        return new SolidColorBrush(ColorFromHex(isBg ? "#13131E" : "#3A3A54"));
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

/// <summary>
/// Distinct color coding for Attack Roll Squares by Grand Solo Turn:
/// 0 = Normal Turn (Electric Purple), 1 = Solo T1 (Cyan), 2 = Solo T2 (Magenta), 3 = Solo T3 (Amber).
/// Parameter: "Border", "Bg", or "Emblem".
/// </summary>
public sealed class GrandSoloTurnToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        int turn = value is int t ? t : 0;
        string mode = parameter?.ToString() ?? "Border";

        string hex = (turn, mode) switch
        {
            (1, "Bg") => "#0D1E27",
            (1, "Emblem") => "#22D3EE",
            (1, _) => "#06B6D4",

            (2, "Bg") => "#241122",
            (2, "Emblem") => "#F472B6",
            (2, _) => "#EC4899",

            (3, "Bg") => "#251A0B",
            (3, "Emblem") => "#FBBF24",
            (3, _) => "#F59E0B",

            (_, "Bg") => "#111119",
            (_, "Emblem") => "#9333EA",
            _ => "#9333EA"
        };

        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class LeftWidgetTemplateSelector : DataTemplateSelector
{
    public DataTemplate? LifeArmorTemplate { get; set; }
    public DataTemplate? ManaTemplate { get; set; }
    public DataTemplate? StatsSavesTemplate { get; set; }
    public DataTemplate? CombatActionsTemplate { get; set; }
    public DataTemplate? SpyFluteAmmoTemplate { get; set; }
    public DataTemplate? ComposersEarTemplate { get; set; }

    public override DataTemplate? SelectTemplate(object item, DependencyObject container)
    {
        if (item is LeftWidgetHostViewModel host)
        {
            return host.WidgetKey switch
            {
                LeftWidgetKeys.LifeArmor => LifeArmorTemplate,
                LeftWidgetKeys.Mana => ManaTemplate,
                LeftWidgetKeys.StatsSaves => StatsSavesTemplate,
                LeftWidgetKeys.CombatActions => CombatActionsTemplate,
                LeftWidgetKeys.SpyFluteAmmo => SpyFluteAmmoTemplate,
                LeftWidgetKeys.ComposersEar => ComposersEarTemplate,
                _ => base.SelectTemplate(item, container)
            };
        }
        return base.SelectTemplate(item, container);
    }
}
