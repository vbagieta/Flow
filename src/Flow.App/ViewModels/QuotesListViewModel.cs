using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Flow.App.Controls;
using Flow.Core.Models;
using Flow.Core.Pricing;
using Flow.Infrastructure;
using Microsoft.Win32;

namespace Flow.App.ViewModels;

public sealed record StatusFilterOption(string Label, QuoteStatus? Status);

public partial class QuotesListViewModel : ObservableObject
{
    private readonly AppServices _services;
    private readonly Action<int> _openQuote;
    private readonly Action<Quote> _openNewQuote;
    private readonly Action _startNewQuote;
    private List<Quote> _all = [];

    public IReadOnlyList<StatusFilterOption> StatusFilters { get; } =
    [
        new("Wszystkie", null),
        new("Szkic", QuoteStatus.Draft),
        new("Wysłana", QuoteStatus.Sent),
        new("Zaakceptowana", QuoteStatus.Accepted),
        new("Odrzucona", QuoteStatus.Rejected),
        new("Zrealizowana", QuoteStatus.Completed),
    ];

    public IReadOnlyList<QuoteStatus> AllStatuses => QuoteStatusExtensions.All;

    public ObservableCollection<Quote> Quotes { get; } = [];

    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private StatusFilterOption selectedStatusFilter;
    [ObservableProperty] private Quote? selectedQuote;

    [ObservableProperty] private int totalCount;
    [ObservableProperty] private decimal totalAcceptedGross;
    [ObservableProperty] private decimal totalProfitEstimate;

    public QuotesListViewModel(AppServices services, Action<int> openQuote, Action<Quote> openNewQuote, Action startNewQuote)
    {
        _services = services;
        _openQuote = openQuote;
        _openNewQuote = openNewQuote;
        _startNewQuote = startNewQuote;
        selectedStatusFilter = StatusFilters[0];
    }

    [RelayCommand]
    private void StartNewQuote() => _startNewQuote();

    public async Task LoadAsync()
    {
        var selectedId = SelectedQuote?.Id;
        _all = await _services.Data.GetQuotesAsync();
        ApplyFilter();
        if (selectedId != null)
            SelectedQuote = Quotes.FirstOrDefault(q => q.Id == selectedId);
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();
    partial void OnSelectedStatusFilterChanged(StatusFilterOption value) => ApplyFilter();

    private void ApplyFilter()
    {
        var q = SearchText.Trim();
        var filtered = _all.Where(x =>
            (SelectedStatusFilter.Status == null || x.Status == SelectedStatusFilter.Status) &&
            (string.IsNullOrEmpty(q) ||
             x.Number.Contains(q, StringComparison.OrdinalIgnoreCase) ||
             x.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ||
             (x.Customer?.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)));

        Quotes.Clear();
        foreach (var item in filtered) Quotes.Add(item);

        TotalCount = Quotes.Count;
        TotalAcceptedGross = _all.Where(x => x.Status is QuoteStatus.Accepted or QuoteStatus.Completed).Sum(x => x.TotalGross);
        TotalProfitEstimate = _all.Where(x => x.Status is QuoteStatus.Accepted or QuoteStatus.Completed).Sum(x => x.TotalNet - x.TotalCost);
    }

    [RelayCommand]
    private void OpenSelected()
    {
        if (SelectedQuote != null) _openQuote(SelectedQuote.Id);
    }

    [RelayCommand]
    private void OpenQuote(Quote? quote)
    {
        if (quote != null) _openQuote(quote.Id);
    }

    [RelayCommand]
    private async Task ChangeStatusAsync(QuoteStatus status)
    {
        if (SelectedQuote == null) return;
        await _services.Data.UpdateQuoteStatusAsync(SelectedQuote.Id, status);
        SelectedQuote.Status = status;
        ApplyFilter();
        _services.Notify($"Zmieniono status zlecenia {SelectedQuote.Number} na „{status.ToPolish()}”.");
    }

    [RelayCommand]
    private async Task DuplicateAsync(Quote? quote)
    {
        var target = quote ?? SelectedQuote;
        if (target == null) return;
        var settings = await _services.Data.GetSettingsAsync();
        var copy = await _services.Data.DuplicateQuoteAsync(target.Id, settings);
        if (copy != null) _openNewQuote(copy);
    }

    [RelayCommand]
    private async Task DeleteAsync(Quote? quote)
    {
        var target = quote ?? SelectedQuote;
        if (target == null) return;
        var confirmed = FlowConfirmDialog.Confirm(
            "Usuwanie wyceny",
            $"Czy na pewno usunąć wycenę {target.Number} ({target.Title})? Tej operacji nie można cofnąć.");
        if (!confirmed) return;

        await _services.Data.DeleteQuoteAsync(target.Id);
        await LoadAsync();
        _services.Notify($"Usunięto wycenę {target.Number}.");
    }

    [RelayCommand]
    private async Task ClearAllQuotesAsync()
    {
        if (_all.Count == 0)
        {
            _services.Notify("Historia wycen jest już pusta.");
            return;
        }
        var confirmed = FlowConfirmDialog.Confirm(
            "Czyszczenie historii wycen",
            $"Czy na pewno usunąć WSZYSTKIE wyceny ({_all.Count} szt.)?\n\nTej operacji nie można cofnąć.",
            confirmLabel: "Usuń wszystkie",
            isDestructive: true);
        if (!confirmed) return;

        await _services.Data.DeleteAllQuotesAsync();
        SelectedQuote = null;
        await LoadAsync();
        _services.Notify("Wyczyszczono wszystkie wyceny.");
    }

    [RelayCommand]
    private async Task ExportClientPdfAsync(Quote? quote) => await ExportPdfAsync(quote ?? SelectedQuote, isInternal: false);

    [RelayCommand]
    private async Task ExportInternalPdfAsync(Quote? quote) => await ExportPdfAsync(quote ?? SelectedQuote, isInternal: true);

    private async Task ExportPdfAsync(Quote? summary, bool isInternal)
    {
        if (summary == null) return;
        var full = await _services.Data.GetQuoteAsync(summary.Id);
        if (full == null) return;
        var settings = await _services.Data.GetSettingsAsync();
        var calc = PricingEngine.Calculate(full);

        var defaultDir = AppPaths.DefaultPdfDir;
        Directory.CreateDirectory(defaultDir);
        var suffix = isInternal ? "wewnetrzny" : "oferta";
        var dlg = new SaveFileDialog
        {
            Title = isInternal ? "Zapisz PDF wewnętrzny" : "Zapisz PDF dla klienta",
            Filter = "Plik PDF (*.pdf)|*.pdf",
            DefaultExt = ".pdf",
            InitialDirectory = defaultDir,
            FileName = $"Flow_{full.FileSafeNumber}_{suffix}.pdf"
        };
        if (dlg.ShowDialog() != true) return;
        try
        {
            if (isInternal) _services.Pdf.GenerateInternalPdf(full, calc, settings, dlg.FileName);
            else _services.Pdf.GenerateClientPdf(full, calc, settings, dlg.FileName);

            _services.Notify($"Wygenerowano PDF: {Path.GetFileName(dlg.FileName)}");
            AppServices.OpenWithDefaultApp(dlg.FileName);
        }
        catch (Exception ex)
        {
            _services.Notify("Błąd generowania PDF: " + ex.Message, isError: true);
        }
    }
}
