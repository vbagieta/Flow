using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Flow.Core.Models;
using Wpf.Ui.Appearance;

namespace Flow.App.ViewModels;

public enum NavSection
{
    QuoteEditor,
    Quotes,
    Filaments,
    Printers,
    Customers,
    Settings
}

public partial class MainViewModel : ObservableObject
{
    private readonly AppServices _services;
    private CancellationTokenSource? _toastCts;

    public QuoteEditorViewModel QuoteEditor { get; }
    public QuotesListViewModel QuotesList { get; }
    public FilamentsViewModel Filaments { get; }
    public PrintersViewModel Printers { get; }
    public CustomersViewModel Customers { get; }
    public SettingsViewModel Settings { get; }

    [ObservableProperty] private NavSection activeSection = NavSection.QuoteEditor;
    [ObservableProperty] private string toastMessage = "";
    [ObservableProperty] private bool toastIsError;
    [ObservableProperty] private bool isToastVisible;
    [ObservableProperty] private bool isDarkTheme = true;

    public string AppVersionLabel { get; } = BuildVersionLabel();

    private static string BuildVersionLabel()
    {
        var v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
        var ver = v != null ? $"{v.Major}.{v.Minor}.{v.Build}" : "1.0.4";
        return $"Flow v{ver}  •  SQLite lokalnie";
    }

    public string ThemeToggleLabel => IsDarkTheme ? "Motyw jasny" : "Motyw ciemny";

    partial void OnIsDarkThemeChanged(bool value) => OnPropertyChanged(nameof(ThemeToggleLabel));

    public MainViewModel(AppServices services)
    {
        _services = services;

        QuoteEditor = new QuoteEditorViewModel(services);
        QuotesList = new QuotesListViewModel(services, OpenQuoteInEditor, OpenDuplicatedQuoteInEditor, () => _ = StartNewQuoteAsync());
        Filaments = new FilamentsViewModel(services);
        Printers = new PrintersViewModel(services);
        Customers = new CustomersViewModel(services);
        Settings = new SettingsViewModel(services);

        _services.ToastRequested += ShowToast;
        _services.CatalogChanged += () => _ = QuoteEditor.ReloadCatalogsAsync();
        _services.DatabaseRestored += () => _ = ReloadAllAsync();
        QuoteEditor.QuoteSaved += () => _ = QuotesList.LoadAsync();
    }

    public async Task InitializeAsync()
    {
        await Task.WhenAll(
            Filaments.LoadAsync(),
            Printers.LoadAsync(),
            Customers.LoadAsync(),
            Settings.LoadAsync(),
            QuotesList.LoadAsync());
        await QuoteEditor.InitializeAsync();
    }

    public async Task ReloadAllAsync()
    {
        await Filaments.LoadAsync();
        await Printers.LoadAsync();
        await Customers.LoadAsync();
        await Settings.LoadAsync();
        await QuotesList.LoadAsync();
        await QuoteEditor.InitializeAsync();
    }

    [RelayCommand]
    private void Navigate(NavSection section)
    {
        ActiveSection = section;
        switch (section)
        {
            case NavSection.Quotes: _ = QuotesList.LoadAsync(); break;
            case NavSection.Filaments: _ = Filaments.LoadAsync(); break;
            case NavSection.Printers: _ = Printers.LoadAsync(); break;
            case NavSection.Customers: _ = Customers.LoadAsync(); break;
            case NavSection.Settings: _ = Settings.LoadAsync(); break;
        }
    }

    [RelayCommand]
    private async Task StartNewQuoteAsync()
    {
        ActiveSection = NavSection.QuoteEditor;
        await QuoteEditor.CreateNewQuoteAsync();
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        IsDarkTheme = !IsDarkTheme;
        ApplicationThemeManager.Apply(IsDarkTheme ? ApplicationTheme.Dark : ApplicationTheme.Light);
        var dicts = System.Windows.Application.Current.Resources.MergedDictionaries;
        var target = new Uri(IsDarkTheme ? "Themes/FlowColors.Dark.xaml" : "Themes/FlowColors.Light.xaml", UriKind.Relative);
        for (int i = 0; i < dicts.Count; i++)
        {
            if (dicts[i].Source?.OriginalString.Contains("FlowColors.", StringComparison.OrdinalIgnoreCase) == true)
            {
                dicts[i] = new System.Windows.ResourceDictionary { Source = target };
                break;
            }
        }
    }

    private void OpenQuoteInEditor(int quoteId)
    {
        ActiveSection = NavSection.QuoteEditor;
        _ = QuoteEditor.OpenQuoteByIdAsync(quoteId);
    }

    private void OpenDuplicatedQuoteInEditor(Quote duplicated)
    {
        ActiveSection = NavSection.QuoteEditor;
        QuoteEditor.LoadQuoteInstance(duplicated);
        _services.Notify("Utworzono kopię wyceny jako nowy szkic.");
    }

    private async void ShowToast(string message, bool isError)
    {
        _toastCts?.Cancel();
        _toastCts = new CancellationTokenSource();
        var token = _toastCts.Token;

        ToastMessage = message;
        ToastIsError = isError;
        IsToastVisible = true;

        try
        {
            await Task.Delay(isError ? 5500 : 3500, token);
            IsToastVisible = false;
        }
        catch (TaskCanceledException) { }
    }
}
