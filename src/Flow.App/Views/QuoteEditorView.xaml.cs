using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Flow.App.ViewModels;
using Flow.Core.Import;
using Flow.Core.Models;

namespace Flow.App.Views;

public partial class QuoteEditorView : UserControl
{
    private QuoteEditorViewModel? _vm;

    public QuoteEditorView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_vm != null) _vm.PreviewModelChanged -= OnPreviewModelChanged;
        _vm = e.NewValue as QuoteEditorViewModel;
        if (_vm != null) _vm.PreviewModelChanged += OnPreviewModelChanged;
    }

    private void OnPreviewModelChanged(ImportResult? result)
    {
        Dispatcher.Invoke(() =>
        {
            if (result == null) Preview3D.Clear();
            else Preview3D.Load(result);
        });
    }

    private void UsageFilament_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _vm == null) return;
        if (sender is ComboBox cb && cb.DataContext is FilamentUsage usage && cb.SelectedItem is Filament fil)
        {
            if (usage.FilamentId != fil.Id)
                _vm.SelectFilamentForUsage(usage, fil);
        }
    }

    private void ExportPdfButton_Click(object sender, RoutedEventArgs e) => OpenButtonMenu(sender as FrameworkElement);

    private void AddItemMenuButton_Click(object sender, RoutedEventArgs e) => OpenButtonMenu(sender as FrameworkElement);

    private void ItemCardMenuButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement btn || btn.DataContext is not QuoteItem item || _vm == null) return;
        var menu = new ContextMenu();
        var dup = new MenuItem { Header = "Duplikuj pozycję", Command = _vm.DuplicateItemCommand, CommandParameter = item };
        var del = new MenuItem { Header = "Usuń pozycję", Command = _vm.RemoveItemCommand, CommandParameter = item };
        menu.Items.Add(dup);
        menu.Items.Add(del);
        menu.PlacementTarget = btn;
        menu.Placement = PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    private static void OpenButtonMenu(FrameworkElement? btn)
    {
        if (btn?.ContextMenu == null) return;
        btn.ContextMenu.PlacementTarget = btn;
        btn.ContextMenu.Placement = PlacementMode.Bottom;
        btn.ContextMenu.IsOpen = true;
    }

    private void LeftColumn_DragOver(object sender, DragEventArgs e)
    {
        bool ok = HasSupportedDropFiles(e);
        e.Effects = ok ? DragDropEffects.Copy : DragDropEffects.None;
        if (ok)
        {
            LeftDropColumn.BorderBrush = TryFindResource("FlowTextPrimary") as Brush ?? LeftDropColumn.BorderBrush;
        }
        e.Handled = true;
    }

    private void LeftColumn_DragLeave(object sender, DragEventArgs e)
    {
        LeftDropColumn.ClearValue(Control.BorderBrushProperty);
    }

    private async void LeftColumn_Drop(object sender, DragEventArgs e)
    {
        LeftDropColumn.ClearValue(Control.BorderBrushProperty);
        await HandleDropAsync(e);
        e.Handled = true;
    }

    private void Root_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = HasSupportedDropFiles(e) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void Root_Drop(object sender, DragEventArgs e)
    {
        LeftDropColumn.ClearValue(Control.BorderBrushProperty);
        await HandleDropAsync(e);
    }

    private static bool HasSupportedDropFiles(DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return false;
        var files = (string[]?)e.Data.GetData(DataFormats.FileDrop);
        return files != null && files.Any(ModelImporter.IsSupported);
    }

    private async Task HandleDropAsync(DragEventArgs e)
    {
        if (_vm == null || !e.Data.GetDataPresent(DataFormats.FileDrop)) return;
        var files = (string[]?)e.Data.GetData(DataFormats.FileDrop);
        if (files == null) return;
        foreach (var f in files.Where(ModelImporter.IsSupported))
            await _vm.ImportFilePathAsync(f, addNewItem: true);
    }
}
