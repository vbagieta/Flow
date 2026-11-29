using System.Windows;

namespace Flow.App.Controls;

/// <summary>
/// Attached properties do pól formularza: sufiks jednostki (zł, g, min, W, %) oraz placeholder.
/// </summary>
public static class InputHelper
{
    public static readonly DependencyProperty UnitProperty =
        DependencyProperty.RegisterAttached(
            "Unit",
            typeof(string),
            typeof(InputHelper),
            new FrameworkPropertyMetadata(string.Empty));

    public static string GetUnit(DependencyObject obj) => (string)obj.GetValue(UnitProperty);
    public static void SetUnit(DependencyObject obj, string value) => obj.SetValue(UnitProperty, value);

    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.RegisterAttached(
            "Placeholder",
            typeof(string),
            typeof(InputHelper),
            new FrameworkPropertyMetadata(string.Empty));

    public static string GetPlaceholder(DependencyObject obj) => (string)obj.GetValue(PlaceholderProperty);
    public static void SetPlaceholder(DependencyObject obj, string value) => obj.SetValue(PlaceholderProperty, value);
}
