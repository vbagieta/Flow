using System.Globalization;
using Flow.Core.Models;

namespace Flow.Mobile.Converters;

public sealed class MoneyConverter : IValueConverter
{
    private static readonly CultureInfo Pl = new("pl-PL");

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is decimal d ? string.Format(Pl, "{0:N2} zł", d)
        : value is double dbl ? string.Format(Pl, "{0:N2} zł", dbl)
        : "0,00 zł";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class HoursConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        decimal h = value is decimal d ? d : 0m;
        int mins = (int)Math.Round(h * 60m);
        return mins < 60 ? $"{mins} min" : $"{mins / 60} h {mins % 60:00} min";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class StatusPolishConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is QuoteStatus s ? s.ToPolish().ToUpperInvariant() : value?.ToString() ?? "";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class NonZeroVisibleConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool v = value switch
        {
            bool b => b,
            int i => i > 0,
            decimal d => d > 0m,
            string s => !string.IsNullOrWhiteSpace(s),
            null => false,
            _ => true
        };
        return Invert ? !v : v;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class HexColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string s && !string.IsNullOrWhiteSpace(s) && s.StartsWith('#'))
        {
            try { return Color.FromArgb(s); } catch { }
        }
        return Color.FromArgb("#3F3F46");
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class DecimalTextConverter : IValueConverter
{
    private static readonly CultureInfo Pl = new("pl-PL");

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is decimal d ? d.ToString("0.##", Pl) : "0";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var s = (value as string)?.Trim();
        if (string.IsNullOrEmpty(s)) return 0m;
        s = s.Replace(" ", "").Replace(',', '.');
        return decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : 0m;
    }
}

public sealed class ActivePillBgConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? Color.FromArgb("#FAFAFA") : Color.FromArgb("#18181B");

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class ActiveTabBgConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? Color.FromArgb("#FAFAFA") : Colors.Transparent;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class ActivePillTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? Color.FromArgb("#09090B") : Color.FromArgb("#A1A1AA");

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class AmsTypeDisplayConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is AmsUnitType t ? t.ToDisplayName() : value?.ToString() ?? "";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
