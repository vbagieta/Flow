using System.Windows.Controls;
using System.Windows.Input;
using Flow.App.ViewModels;
using Flow.Core.Models;

namespace Flow.App.Views;

public partial class QuotesListView : UserControl
{
    public QuotesListView()
    {
        InitializeComponent();
    }

    private void QuotesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is QuotesListViewModel vm && vm.SelectedQuote != null)
            vm.OpenSelectedCommand.Execute(null);
    }

    private void QuickStatus_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || DataContext is not QuotesListViewModel vm || vm.SelectedQuote == null) return;
        if (e.AddedItems.Count > 0 && e.AddedItems[0] is QuoteStatus st && st != vm.SelectedQuote.Status)
            vm.ChangeStatusCommand.Execute(st);
    }
}
