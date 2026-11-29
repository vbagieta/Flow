using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Wpf.Ui.Controls;

namespace Flow.App.Controls;

public partial class FlowConfirmDialog : Window
{
    public FlowConfirmDialog()
    {
        InitializeComponent();
        MouseLeftButtonDown += (_, e) =>
        {
            if (e.ButtonState == MouseButtonState.Pressed) DragMove();
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { DialogResult = false; Close(); }
        };
    }

    private void ConfirmBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void CancelBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    public static bool Confirm(string title, string message, string confirmLabel = "Usuń", bool isDestructive = true)
    {
        var dlg = new FlowConfirmDialog();
        dlg.TitleText.Text = title;
        dlg.MessageText.Text = message;
        dlg.ConfirmBtn.Content = confirmLabel;

        if (isDestructive)
        {
            dlg.ConfirmBtn.Appearance = ControlAppearance.Danger;
            dlg.DialogIcon.Symbol = SymbolRegular.Delete24;
            dlg.DialogIcon.Foreground = dlg.TryFindResource("FlowDanger") as Brush ?? Brushes.Red;
            dlg.IconBadge.Background = dlg.TryFindResource("FlowDangerBg") as Brush ?? Brushes.Transparent;
            dlg.IconBadge.BorderBrush = dlg.TryFindResource("FlowDangerBorder") as Brush ?? Brushes.Red;
        }
        else
        {
            dlg.ConfirmBtn.Appearance = ControlAppearance.Primary;
            dlg.DialogIcon.Symbol = SymbolRegular.ArrowUpload24;
            dlg.DialogIcon.Foreground = dlg.TryFindResource("FlowTextPrimary") as Brush ?? Brushes.White;
            dlg.IconBadge.Background = dlg.TryFindResource("FlowBadgeBg") as Brush ?? Brushes.Transparent;
            dlg.IconBadge.BorderBrush = dlg.TryFindResource("FlowBorderSubtle") as Brush ?? Brushes.Gray;
        }

        var owner = Application.Current?.MainWindow;
        if (owner != null && owner.IsLoaded && owner.IsVisible)
            dlg.Owner = owner;
        else
            dlg.WindowStartupLocation = WindowStartupLocation.CenterScreen;

        return dlg.ShowDialog() == true;
    }

    public static void ShowAlert(string title, string message, bool isError = true)
    {
        var dlg = new FlowConfirmDialog();
        dlg.TitleText.Text = title;
        dlg.MessageText.Text = message;
        dlg.CancelBtn.Visibility = Visibility.Collapsed;
        dlg.ConfirmBtn.Content = "OK";
        dlg.ConfirmBtn.Appearance = isError ? ControlAppearance.Danger : ControlAppearance.Primary;
        dlg.DialogIcon.Symbol = isError ? SymbolRegular.ErrorCircle24 : SymbolRegular.Info24;
        dlg.DialogIcon.Foreground = dlg.TryFindResource(isError ? "FlowDanger" : "FlowTextPrimary") as Brush ?? Brushes.White;
        dlg.IconBadge.Background = dlg.TryFindResource(isError ? "FlowDangerBg" : "FlowBadgeBg") as Brush ?? Brushes.Transparent;
        dlg.IconBadge.BorderBrush = dlg.TryFindResource(isError ? "FlowDangerBorder" : "FlowBorderSubtle") as Brush ?? Brushes.Gray;

        var owner = Application.Current?.MainWindow;
        if (owner != null && owner.IsLoaded && owner.IsVisible)
            dlg.Owner = owner;
        else
            dlg.WindowStartupLocation = WindowStartupLocation.CenterScreen;

        dlg.ShowDialog();
    }
}
