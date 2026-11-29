using System.Windows.Controls;
using Flow.App.ViewModels;

namespace Flow.App.Views;

public partial class FilamentsView : UserControl
{
    public FilamentsView()
    {
        InitializeComponent();
    }

    private void MaterialType_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded && DataContext is FilamentsViewModel vm)
            vm.UpdateDensityForMaterialType();
    }
}
