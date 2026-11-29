using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using Flow.Core.Models;

namespace Flow.App.Converters;

public sealed class HexToBrushConverter : IValueConverter
{
    private static readonly Brush CheckerboardBrush = CreateCheckerboardBrush();

    private static DrawingBrush CreateCheckerboardBrush()
    {
        var light = new SolidColorBrush(Color.FromRgb(226, 232, 240));
        var dark = new SolidColorBrush(Color.FromRgb(100, 116, 139));
        light.Freeze();
        dark.Freeze();

        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(light, null, new RectangleGeometry(new Rect(0, 0, 8, 8))));
        var darkSquares = new GeometryGroup();
        darkSquares.Children.Add(new RectangleGeometry(new Rect(0, 0, 4, 4)));
        darkSquares.Children.Add(new RectangleGeometry(new Rect(4, 4, 4, 4)));
        group.Children.Add(new GeometryDrawing(dark, null, darkSquares));
        group.Freeze();

        var brush = new DrawingBrush(group)
        {
            Viewport = new Rect(0, 0, 8, 8),
            ViewportUnits = BrushMappingMode.Absolute,
            TileMode = TileMode.Tile
        };
        brush.Freeze();
        return brush;
    }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string hex && !string.IsNullOrWhiteSpace(hex))
        {
            var trimmed = hex.Trim();
            if (string.Equals(trimmed, "transparent", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "przezroczysty", StringComparison.OrdinalIgnoreCase))
            {
                return CheckerboardBrush;
            }
            try
            {
                if (!trimmed.StartsWith('#')) trimmed = "#" + trimmed;
                var color = (Color)ColorConverter.ConvertFromString(trimmed);
                if (color.A == 0) return CheckerboardBrush;
                var brush = new SolidColorBrush(color);
                brush.Freeze();
                return brush;
            }
            catch { }
        }
        return Brushes.Transparent;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class QuoteStatusPolishConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is QuoteStatus s ? s.ToPolish() : value?.ToString() ?? "";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class QuoteStatusBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var hex = value switch
        {
            QuoteStatus.Draft => "#71717A",
            QuoteStatus.Sent => "#FAFAFA",
            QuoteStatus.Accepted => "#10B981",
            QuoteStatus.Rejected => "#EF4444",
            QuoteStatus.Completed => "#10B981",
            _ => "#71717A"
        };
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class QuoteStatusBackgroundConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var hex = value switch
        {
            QuoteStatus.Draft => "#18181B",
            QuoteStatus.Sent => "#18181B",
            QuoteStatus.Accepted => "#1A10B981",
            QuoteStatus.Rejected => "#1AEF4444",
            QuoteStatus.Completed => "#2610B981",
            _ => "#18181B"
        };
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class QuoteStatusBorderConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var hex = value switch
        {
            QuoteStatus.Draft => "#3F3F46",
            QuoteStatus.Sent => "#FAFAFA",
            QuoteStatus.Accepted => "#10B981",
            QuoteStatus.Rejected => "#EF4444",
            QuoteStatus.Completed => "#10B981",
            _ => "#3F3F46"
        };
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class BoolToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool b = value switch
        {
            bool bv => bv,
            int iv => iv > 0,
            long lv => lv > 0,
            decimal dv => dv > 0m,
            double dbl => dbl > 1e-9,
            float flt => flt > 1e-6f,
            string sv => !string.IsNullOrWhiteSpace(sv),
            null => false,
            _ => true
        };
        if (Invert) b = !b;
        return b ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class PolishMoneyConverter : IValueConverter
{
    private static readonly CultureInfo Pl = new("pl-PL");

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is decimal d ? string.Format(Pl, "{0:N2} zł", d)
        : value is double dbl ? string.Format(Pl, "{0:N2} zł", dbl)
        : "0,00 zł";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class HoursFormatConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        decimal h = value switch
        {
            decimal d => d,
            double dbl => (decimal)dbl,
            _ => 0m
        };
        int mins = (int)Math.Round(h * 60m);
        return mins < 60 ? $"{mins} min" : $"{mins / 60} h {mins % 60:00} min";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class FlexibleDecimalConverter : IValueConverter
{
    private static readonly CultureInfo Pl = new("pl-PL");

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var fmt = parameter as string ?? "0.##";
        return value is decimal d ? d.ToString(fmt, Pl) : "0";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var s = (value as string)?.Trim();
        if (string.IsNullOrEmpty(s)) return 0m;
        s = s.Replace(" ", "").Replace(',', '.');
        return decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)
            ? d
            : DependencyProperty.UnsetValue;
    }
}

public sealed class BytesToSizeConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        long bytes = value is long l ? l : 0;
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:0.0} KB";
        return $"{bytes / (1024.0 * 1024.0):0.00} MB";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class AmsUnitTypeConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is AmsUnitType t ? t.ToDisplayName() : value?.ToString() ?? "";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
