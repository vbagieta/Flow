using Flow.Mobile.ViewModels;

namespace Flow.Mobile.Views;

public partial class MainShellPage : ContentPage
{
    private readonly MainMobileViewModel _vm = new();

    public MainShellPage()
    {
        InitializeComponent();
        BindingContext = _vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_vm.Quote.Items.Count == 0 && string.IsNullOrEmpty(_vm.QuoteNumberText))
            await _vm.InitializeAsync();
    }
}
