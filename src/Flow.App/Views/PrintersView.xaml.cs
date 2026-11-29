using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Flow.App.ViewModels;
using Flow.Core.Presets;

namespace Flow.App.Views;

public partial class PrintersView : UserControl
{
    public PrintersView()
    {
        InitializeComponent();
    }

    private void BambuPresetsButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.ContextMenu is not ContextMenu menu) return;
        if (DataContext is not PrintersViewModel vm) return;

        menu.Items.Clear();

        var addAll = new MenuItem
        {
            Header = "Dodaj wszystkie brakujące presety Bambu Lab",
            FontWeight = FontWeights.SemiBold,
            Command = vm.AddAllPresetsCommand
        };
        menu.Items.Add(addAll);
        menu.Items.Add(new Separator());

        foreach (var preset in BambuLabPresets.Printers)
        {
            var item = new MenuItem
            {
                Header = $"{preset.Name}  (PLA: {preset.PowerWatts.AvgPla:0} W, {preset.Depreciation.EstimatedPricePln:0} zł)",
                Command = vm.AddPresetCommand,
                CommandParameter = preset
            };
            menu.Items.Add(item);
        }

        menu.PlacementTarget = btn;
        menu.Placement = PlacementMode.Bottom;
        menu.IsOpen = true;
    }
}
