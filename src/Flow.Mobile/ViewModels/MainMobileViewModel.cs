using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Flow.Core.Import;
using Flow.Core.Models;
using Flow.Core.Presets;
using Flow.Core.Pricing;
using Flow.Infrastructure;
using Flow.Infrastructure.Backup;
using Flow.Infrastructure.Data;
using Flow.Infrastructure.Pdf;
using Microsoft.EntityFrameworkCore;

namespace Flow.Mobile.ViewModels;

public partial class MainMobileViewModel : ObservableObject
{
    public DataService Data { get; } = new();
    private readonly Lazy<PdfService> _pdf = new(() => new PdfService());
    public PdfService Pdf => _pdf.Value;
    public BackupService Backup { get; } = new();

    // ---- Nawigacja dolna (0=Kalkulator, 1=Katalog, 2=Historia, 3=Ustawienia) ----
    [ObservableProperty] private int activeTabIndex;
    [ObservableProperty] private string headerSubtitle = "// KALKULATOR WYCEN";

    public bool IsCalculatorTab => ActiveTabIndex == 0;
    public bool IsCatalogTab => ActiveTabIndex == 1;
    public bool IsHistoryTab => ActiveTabIndex == 2;
    public bool IsSettingsTab => ActiveTabIndex == 3;

    // ---- Katalog (0=Filamenty, 1=Drukarki, 2=Klienci) ----
    [ObservableProperty] private int catalogSubTabIndex;
    public bool IsFilamentsSubTab => CatalogSubTabIndex == 0;
    public bool IsPrintersSubTab => CatalogSubTabIndex == 1;
    public bool IsCustomersSubTab => CatalogSubTabIndex == 2;

    public ObservableCollection<Filament> Filaments { get; } = [];
    public ObservableCollection<Printer> Printers { get; } = [];
    public ObservableCollection<Customer> Customers { get; } = [];
    public ObservableCollection<Quote> Quotes { get; } = [];
    public ObservableCollection<Quote> FilteredQuotes { get; } = [];

    // ---- Kalkulator ----
    [ObservableProperty] private Quote quote = new();
    [ObservableProperty] private string quoteNumberText = "";
    [ObservableProperty] private QuoteItem? selectedItem;
    [ObservableProperty] private Printer? selectedItemPrinter;
    [ObservableProperty] private Customer? selectedCustomer;
    [ObservableProperty] private QuoteCalculation calculation = new();
    [ObservableProperty] private ItemCalculation? selectedItemCalculation;
    [ObservableProperty] private decimal targetGrossTotal;
    [ObservableProperty] private string statusMessage = "";
    [ObservableProperty] private bool isToastVisible;
    [ObservableProperty] private bool hasMissingBambuPresets = true;

    // ---- Niestandardowe modale wyboru (zamiast systemowych dialogów Androida) ----
    [ObservableProperty] private bool isCustomerPickerOpen;
    [ObservableProperty] private string customerPickerSearch = "";
    public ObservableCollection<Customer> FilteredCustomers { get; } = [];
    [ObservableProperty] private bool isPrinterPickerOpen;

    public string SelectedCustomerDisplay => SelectedCustomer?.Name ?? "Wybierz klienta...";
    public string SelectedPrinterDisplay => SelectedItemPrinter?.DisplayName ?? "Wybierz drukarkę...";

    private CancellationTokenSource? _toastCts;

    // ---- Historia (filtry) ----
    [ObservableProperty] private string historySearch = "";
    [ObservableProperty] private string historyStatusFilter = "Wszystkie";

    // ---- Edytory modalne (Katalog) ----
    [ObservableProperty] private Filament? editingFilament;
    [ObservableProperty] private bool isFilamentEditorOpen;
    [ObservableProperty] private Printer? editingPrinter;
    [ObservableProperty] private bool isPrinterEditorOpen;
    [ObservableProperty] private Customer? editingCustomer;
    [ObservableProperty] private bool isCustomerEditorOpen;

    public IReadOnlyList<string> MaterialOptions => Flow.Core.Materials.MaterialTypes.Names;
    public IReadOnlyList<AmsUnitType> AmsTypeOptions => AmsUnitTypeExtensions.All;

    public bool IsVat0 => Quote.VatRate == 0m;
    public bool IsVat8 => Quote.VatRate == 8m;
    public bool IsVat23 => Quote.VatRate == 23m;

    public bool IsFilterAll => HistoryStatusFilter == "Wszystkie";
    public bool IsFilterDraft => HistoryStatusFilter == "Szkic";
    public bool IsFilterSent => HistoryStatusFilter == "Wysłana";
    public bool IsFilterAccepted => HistoryStatusFilter == "Zaakceptowana";
    public bool IsFilterRejected => HistoryStatusFilter == "Odrzucona";
    public bool IsFilterCompleted => HistoryStatusFilter == "Zrealizowana";

    // ---- Ustawienia ----
    [ObservableProperty] private CompanySettings settings = new();

    private bool _suppressRecalc;

    public IReadOnlyList<QuoteStatus> StatusOptions => QuoteStatusExtensions.All;
    public IReadOnlyList<decimal> VatOptions { get; } = [0m, 8m, 23m];
    public IReadOnlyList<string> HistoryFilterOptions { get; } = ["Wszystkie", "Szkic", "Wysłana", "Zaakceptowana", "Odrzucona", "Zrealizowana"];

    public async Task InitializeAsync()
    {
        try
        {
            AppPaths.SetDataDir(FileSystem.AppDataDirectory);
            DatabaseInitializer.Initialize();
            await ReloadAllAsync();
            await CreateNewQuoteAsync();
        }
        catch (Exception ex)
        {
            Notify($"Błąd startu: {ex.Message}");
        }
    }

    public async Task ReloadAllAsync()
    {
        Settings = await Data.GetSettingsAsync();

        var fils = await Data.GetFilamentsAsync();
        Filaments.Clear();
        foreach (var f in fils) Filaments.Add(f);

        var prs = await Data.GetPrintersAsync();
        Printers.Clear();
        foreach (var p in prs) Printers.Add(p);
        HasMissingBambuPresets = BambuLabPresets.Printers.Any(preset =>
        {
            var expected = BambuLabPresets.ToPrinter(preset).DisplayName;
            return !Printers.Any(p => string.Equals(p.DisplayName, expected, StringComparison.OrdinalIgnoreCase));
        });

        var custs = await Data.GetCustomersAsync();
        Customers.Clear();
        foreach (var c in custs) Customers.Add(c);
        ApplyCustomerPickerFilter();

        var qs = await Data.GetQuotesAsync();
        Quotes.Clear();
        foreach (var q in qs) Quotes.Add(q);
        ApplyHistoryFilter();
    }

    partial void OnActiveTabIndexChanged(int value)
    {
        OnPropertyChanged(nameof(IsCalculatorTab));
        OnPropertyChanged(nameof(IsCatalogTab));
        OnPropertyChanged(nameof(IsHistoryTab));
        OnPropertyChanged(nameof(IsSettingsTab));
        HeaderSubtitle = value switch
        {
            0 => "// KALKULATOR WYCEN",
            1 => "// FILAMENTY, DRUKARKI I KLIENCI",
            2 => "// ARCHIWUM WYCEN",
            3 => "// KONFIGURACJA",
            _ => "// FLOW"
        };
    }

    partial void OnCatalogSubTabIndexChanged(int value)
    {
        OnPropertyChanged(nameof(IsFilamentsSubTab));
        OnPropertyChanged(nameof(IsPrintersSubTab));
        OnPropertyChanged(nameof(IsCustomersSubTab));
    }

    [RelayCommand] private void SelectTab(string index) => ActiveTabIndex = int.TryParse(index, out var i) ? i : 0;
    [RelayCommand] private void SelectCatalogSubTab(string index) => CatalogSubTabIndex = int.TryParse(index, out var i) ? i : 0;

    // =========================================================================
    // KALKULATOR
    // =========================================================================

    [RelayCommand]
    public async Task CreateNewQuoteAsync()
    {
        Settings = await Data.GetSettingsAsync();
        var q = DataService.NewQuote(Settings);
        LoadQuoteInstance(q);
        QuoteNumberText = await Data.PeekNextNumberAsync(q.CreatedAt);
    }

    public void LoadQuoteInstance(Quote q)
    {
        DetachQuoteHandlers(Quote);
        _suppressRecalc = true;
        Quote = q;
        AttachQuoteHandlers(Quote);
        SelectedCustomer = q.CustomerId != null ? Customers.FirstOrDefault(c => c.Id == q.CustomerId) : null;
        QuoteNumberText = q.Sequence > 0 ? q.Number : "";
        SelectedItem = q.Items.FirstOrDefault();
        SyncSelectedPrinterFromItem();
        _suppressRecalc = false;
        Recalculate();
    }

    private void AttachQuoteHandlers(Quote q)
    {
        q.PropertyChanged += OnQuotePropertyChanged;
        q.Items.CollectionChanged += OnItemsCollectionChanged;
        foreach (var item in q.Items) AttachItemHandlers(item);
    }

    private void DetachQuoteHandlers(Quote q)
    {
        q.PropertyChanged -= OnQuotePropertyChanged;
        q.Items.CollectionChanged -= OnItemsCollectionChanged;
        foreach (var item in q.Items) DetachItemHandlers(item);
    }

    private void AttachItemHandlers(QuoteItem item)
    {
        item.PropertyChanged += OnItemPropertyChanged;
        item.FilamentUsages.CollectionChanged += OnUsagesChanged;
        foreach (var u in item.FilamentUsages) u.PropertyChanged += OnUsagePropertyChanged;
        item.AmsUsages.CollectionChanged += OnAmsChanged;
        foreach (var a in item.AmsUsages) a.PropertyChanged += OnAmsPropertyChanged;
    }

    private void DetachItemHandlers(QuoteItem item)
    {
        item.PropertyChanged -= OnItemPropertyChanged;
        item.FilamentUsages.CollectionChanged -= OnUsagesChanged;
        foreach (var u in item.FilamentUsages) u.PropertyChanged -= OnUsagePropertyChanged;
        item.AmsUsages.CollectionChanged -= OnAmsChanged;
        foreach (var a in item.AmsUsages) a.PropertyChanged -= OnAmsPropertyChanged;
    }

    private void OnQuotePropertyChanged(object? s, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(Quote.TotalNet) or nameof(Quote.TotalGross) or nameof(Quote.TotalCost)) return;
        Recalculate();
    }

    private void OnItemsCollectionChanged(object? s, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems != null) foreach (QuoteItem i in e.OldItems) DetachItemHandlers(i);
        if (e.NewItems != null) foreach (QuoteItem i in e.NewItems) AttachItemHandlers(i);
        Recalculate();
    }

    private void OnItemPropertyChanged(object? s, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(QuoteItem.CachedNetTotal) or nameof(QuoteItem.HasConfigurationWarning) or nameof(QuoteItem.ConfigurationWarningTooltip))
            return;
        if (s is QuoteItem item && e.PropertyName == nameof(QuoteItem.Quantity) && Settings.ApplyQuantityDiscountsByDefault)
        {
            var auto = Settings.GetQuantityDiscount(item.Quantity);
            if (item.QuantityDiscountPercent != auto) item.QuantityDiscountPercent = auto;
        }
        Recalculate();
    }

    private void OnUsagesChanged(object? s, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems != null) foreach (FilamentUsage u in e.OldItems) u.PropertyChanged -= OnUsagePropertyChanged;
        if (e.NewItems != null) foreach (FilamentUsage u in e.NewItems) u.PropertyChanged += OnUsagePropertyChanged;
        UpdatePowerWattsForSelectedItem();
        Recalculate();
    }

    private void OnUsagePropertyChanged(object? s, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FilamentUsage.MaterialType)) UpdatePowerWattsForSelectedItem();
        Recalculate();
    }

    private void OnAmsChanged(object? s, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems != null) foreach (QuoteItemAmsUsage a in e.OldItems) a.PropertyChanged -= OnAmsPropertyChanged;
        if (e.NewItems != null) foreach (QuoteItemAmsUsage a in e.NewItems) a.PropertyChanged += OnAmsPropertyChanged;
        Recalculate();
    }

    private void OnAmsPropertyChanged(object? s, PropertyChangedEventArgs e) => Recalculate();

    partial void OnSelectedCustomerChanged(Customer? value)
    {
        OnPropertyChanged(nameof(SelectedCustomerDisplay));
        if (_suppressRecalc) return;
        Quote.CustomerId = value?.Id;
        Quote.Customer = value;
    }

    partial void OnSelectedItemChanged(QuoteItem? value)
    {
        SyncSelectedPrinterFromItem();
        Recalculate();
    }

    partial void OnSelectedItemPrinterChanged(Printer? value)
    {
        OnPropertyChanged(nameof(SelectedPrinterDisplay));
        if (_suppressRecalc || SelectedItem == null || value == null) return;
        if (SelectedItem.PrinterId == value.Id && SelectedItem.PrinterName == value.DisplayName) return;
        PricingEngine.ApplyPrinter(SelectedItem, value);
        Recalculate();
    }

    partial void OnCustomerPickerSearchChanged(string value) => ApplyCustomerPickerFilter();

    private void ApplyCustomerPickerFilter()
    {
        var q = (CustomerPickerSearch ?? "").Trim();
        var list = Customers.Where(c =>
            string.IsNullOrEmpty(q) ||
            c.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
            c.Nip.Contains(q, StringComparison.OrdinalIgnoreCase) ||
            c.Email.Contains(q, StringComparison.OrdinalIgnoreCase));
        FilteredCustomers.Clear();
        foreach (var c in list) FilteredCustomers.Add(c);
    }

    [RelayCommand]
    private void SelectQuoteItem(QuoteItem? item)
    {
        if (item != null) SelectedItem = item;
    }

    [RelayCommand]
    private void OpenCustomerPicker()
    {
        CustomerPickerSearch = "";
        ApplyCustomerPickerFilter();
        IsCustomerPickerOpen = true;
    }

    [RelayCommand] private void CloseCustomerPicker() => IsCustomerPickerOpen = false;

    [RelayCommand]
    private void PickCustomer(Customer? customer)
    {
        SelectedCustomer = customer;
        IsCustomerPickerOpen = false;
    }

    [RelayCommand]
    private void AddNewCustomerFromPicker()
    {
        IsCustomerPickerOpen = false;
        OpenNewCustomer();
    }

    [RelayCommand] private void OpenPrinterPicker() => IsPrinterPickerOpen = true;
    [RelayCommand] private void ClosePrinterPicker() => IsPrinterPickerOpen = false;

    [RelayCommand]
    private void PickPrinter(Printer? printer)
    {
        if (printer != null) SelectedItemPrinter = printer;
        IsPrinterPickerOpen = false;
    }

    private void SyncSelectedPrinterFromItem()
    {
        _suppressRecalc = true;
        SelectedItemPrinter = SelectedItem?.PrinterId != null ? Printers.FirstOrDefault(p => p.Id == SelectedItem.PrinterId) : null;
        _suppressRecalc = false;
    }

    private void UpdatePowerWattsForSelectedItem()
    {
        if (SelectedItem == null || SelectedItemPrinter == null || SelectedItem.IsPowerWattsManual) return;
        SelectedItem.PrinterPowerWatts = PricingEngine.ResolvePowerWatts(
            SelectedItemPrinter, SelectedItem.FilamentUsages.Select(u => u.MaterialType));
        if (SelectedItem.PrinterHasHeatedChamber)
            SelectedItem.UseHeatedChamber = SelectedItem.FilamentUsages.Any(u => BambuLabPresets.IsHighTempEngineering(u.MaterialType));
    }

    public void Recalculate()
    {
        if (_suppressRecalc) return;
        var calc = PricingEngine.Calculate(Quote);
        Calculation = calc;
        foreach (var ic in calc.Items) ic.Item.CachedNetTotal = ic.NetTotal;
        SelectedItemCalculation = SelectedItem != null ? calc.Items.FirstOrDefault(x => ReferenceEquals(x.Item, SelectedItem)) : null;
        Quote.TotalNet = calc.TotalNet;
        Quote.TotalGross = calc.TotalGross;
        Quote.TotalCost = calc.TotalCost;
    }

    [RelayCommand]
    private void AddManualItem()
    {
        var item = new QuoteItem
        {
            Name = $"Wydruk {Quote.Items.Count + 1}",
            Quantity = 1,
            PiecesPerPrint = 1,
            PrintTimeMinutes = 60,
            PrepMinutes = Settings.DefaultPrepMinutes,
            PostProcessMinutesPerPiece = Settings.DefaultPostProcessMinutesPerPiece
        };
        if (Filaments.FirstOrDefault() is { } f)
        {
            var u = new FilamentUsage { Grams = 50 };
            u.ApplyFilament(f);
            item.FilamentUsages.Add(u);
        }
        PricingEngine.ApplyPrinter(item, Printers.FirstOrDefault());
        Quote.Items.Add(item);
        SelectedItem = item;
        Recalculate();
    }

    [RelayCommand]
    private async Task ImportPrintFileAsync()
    {
        try
        {
            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Wybierz plik G-code, 3MF lub STL"
            });
            if (result == null) return;

            var imported = ModelImporter.Import(result.FullPath);
            var item = new QuoteItem
            {
                Name = Path.GetFileNameWithoutExtension(result.FileName),
                Quantity = 1,
                PiecesPerPrint = 1,
                PrintTimeMinutes = imported.PrintTimeMinutes ?? 60m,
                PrepMinutes = Settings.DefaultPrepMinutes,
                PostProcessMinutesPerPiece = Settings.DefaultPostProcessMinutesPerPiece,
                SourceFileName = result.FileName,
                SlicerName = imported.SlicerName ?? ""
            };

            if (imported.Filaments.Count > 0)
            {
                foreach (var inf in imported.Filaments)
                {
                    var u = new FilamentUsage { Grams = Math.Round(inf.Grams, 1), MaterialType = inf.MaterialType ?? "PLA", FilamentName = inf.MaterialType ?? "Filament" };
                    var match = Filaments.FirstOrDefault(f => string.Equals(f.MaterialType, inf.MaterialType, StringComparison.OrdinalIgnoreCase));
                    if (match != null) u.ApplyFilament(match);
                    item.FilamentUsages.Add(u);
                }
            }
            else if (Filaments.FirstOrDefault() is { } f)
            {
                var u = new FilamentUsage { Grams = 50 };
                u.ApplyFilament(f);
                item.FilamentUsages.Add(u);
            }

            PricingEngine.ApplyPrinter(item, Printers.FirstOrDefault());
            Quote.Items.Add(item);
            SelectedItem = item;
            Recalculate();
            Notify($"Zaimportowano: {result.FileName}");
        }
        catch (Exception ex)
        {
            Notify($"Błąd importu: {ex.Message}");
        }
    }

    [RelayCommand]
    private void RemoveSelectedItem()
    {
        if (SelectedItem == null) return;
        Quote.Items.Remove(SelectedItem);
        SelectedItem = Quote.Items.FirstOrDefault();
        Recalculate();
    }

    [RelayCommand]
    private void SetVatRate(string rate)
    {
        if (decimal.TryParse(rate, out var v))
        {
            Quote.VatRate = v;
            OnPropertyChanged(nameof(IsVat0));
            OnPropertyChanged(nameof(IsVat8));
            OnPropertyChanged(nameof(IsVat23));
        }
    }

    [RelayCommand]
    private void ClearCustomer() => SelectedCustomer = null;

    [RelayCommand]
    private void AddFilamentUsage()
    {
        if (SelectedItem == null) return;
        var u = new FilamentUsage { Grams = 25m };
        if (Filaments.FirstOrDefault() is { } f) u.ApplyFilament(f);
        SelectedItem.FilamentUsages.Add(u);
        Recalculate();
    }

    [RelayCommand]
    private void RemoveFilamentUsage(FilamentUsage? u)
    {
        if (SelectedItem == null || u == null) return;
        SelectedItem.FilamentUsages.Remove(u);
        Recalculate();
    }

    [RelayCommand]
    private void SetExternalDryingHours(string? preset)
    {
        if (SelectedItem == null) return;
        SelectedItem.DryingHours = preset switch
        {
            "print" => SelectedItemCalculation != null ? Math.Round(SelectedItemCalculation.TotalPrintHours, 2) : Math.Round(SelectedItem.PrintTimeMinutes / 60m, 2),
            "4" => 4m,
            "8" => 8m,
            _ => SelectedItem.DryingHours
        };
    }

    [RelayCommand]
    private void SetAmsDryingHoursToPrint(QuoteItemAmsUsage? ams)
    {
        if (ams == null || SelectedItem == null) return;
        ams.DryingHours = SelectedItemCalculation != null
            ? Math.Round(SelectedItemCalculation.TotalPrintHours, 2)
            : Math.Round(SelectedItem.PrintTimeMinutes / 60m, 2);
    }

    [RelayCommand]
    private void SetAmsDryingHours4(QuoteItemAmsUsage? ams)
    {
        if (ams != null) ams.DryingHours = 4m;
    }

    [RelayCommand]
    private void SetAmsDryingHours8(QuoteItemAmsUsage? ams)
    {
        if (ams != null) ams.DryingHours = 8m;
    }

    [RelayCommand]
    private void ApplyTargetGrossTotal()
    {
        if (TargetGrossTotal <= 0m) return;
        decimal vatFactor = 1m + (Quote.VatRate / 100m);
        decimal targetNet = PricingEngine.Round2(TargetGrossTotal / vatFactor);
        decimal itemsNet = Calculation.ItemsNet;
        decimal packaging = PricingEngine.Round2(Math.Max(0, Quote.PackagingCost));
        decimal shipping = PricingEngine.Round2(Math.Max(0, Quote.ShippingCost));
        decimal needed = Math.Max(0m, itemsNet + packaging + shipping - targetNet);
        Quote.UseOrderDiscountAmount = true;
        Quote.DiscountAmount = PricingEngine.Round2(Math.Min(itemsNet, needed));
        Recalculate();
    }

    [RelayCommand]
    public async Task<bool> SaveQuoteAsync()
    {
        if (Quote.Items.Count == 0)
        {
            Notify("Dodaj przynajmniej jedną pozycję przed zapisaniem.");
            return false;
        }

        var parts = (QuoteNumberText ?? "").Trim().Split('/');
        if (parts.Length != 3
            || !int.TryParse(parts[0], out int y) || y < 2000 || y > 2100
            || !int.TryParse(parts[1], out int m) || m < 1 || m > 12
            || !int.TryParse(parts[2], out int seq) || seq < 1)
        {
            Notify("Nieprawidłowy numer wyceny (format RRRR/MM/NNN).");
            return false;
        }

        if (await Data.IsQuoteNumberTakenAsync(y, m, seq, Quote.Id))
        {
            Notify($"Numer {Quote.FormatNumber(y, m, seq)} jest już zajęty.");
            return false;
        }

        Quote.Year = y;
        Quote.Month = m;
        Quote.Sequence = seq;

        Recalculate();
        await Data.SaveQuoteAsync(Quote);
        QuoteNumberText = Quote.Number;
        await ReloadAllAsync();
        Notify($"Zapisano wycenę {Quote.Number}.");
        return true;
    }

    [RelayCommand]
    private async Task ExportPdfAsync(string mode)
    {
        bool isInternal = string.Equals(mode, "internal", StringComparison.OrdinalIgnoreCase);
        if (Quote.Id == 0 && !await SaveQuoteAsync()) return;

        var fileName = isInternal ? $"Flow_Wewnetrzny_{Quote.FileSafeNumber}.pdf" : $"Flow_Wycena_{Quote.FileSafeNumber}.pdf";
        var path = Path.Combine(FileSystem.CacheDirectory, fileName);

        if (isInternal) Pdf.GenerateInternalPdf(Quote, Calculation, Settings, path);
        else Pdf.GenerateClientPdf(Quote, Calculation, Settings, path);

        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = fileName,
            File = new ShareFile(path)
        });
    }

    // =========================================================================
    // KATALOG: FILAMENTY, DRUKARKI, KLIENCI
    // =========================================================================

    [RelayCommand]
    private void OpenFabAction()
    {
        if (CatalogSubTabIndex == 0) OpenNewFilament();
        else if (CatalogSubTabIndex == 1) OpenNewPrinter();
        else OpenNewCustomer();
    }

    [RelayCommand]
    private void OpenNewFilament()
    {
        EditingFilament = new Filament { Manufacturer = "Bambu Lab", MaterialType = "PLA", ColorName = "Czarny", ColorHex = "#000000", SpoolPrice = 89.99m, SpoolWeightGrams = 1000m, Density = 1.26m, Diameter = 1.75m };
        IsFilamentEditorOpen = true;
    }

    [RelayCommand]
    private void EditFilament(Filament? f)
    {
        if (f == null) return;
        EditingFilament = new Filament
        {
            Id = f.Id, Manufacturer = f.Manufacturer, Series = f.Series, MaterialType = f.MaterialType,
            ColorName = f.ColorName, ColorHex = f.ColorHex, SpoolPrice = f.SpoolPrice,
            SpoolWeightGrams = f.SpoolWeightGrams, Density = f.Density, Diameter = f.Diameter, Notes = f.Notes
        };
        IsFilamentEditorOpen = true;
    }

    [RelayCommand]
    private async Task SaveEditingFilamentAsync()
    {
        if (EditingFilament == null) return;
        await Data.SaveFilamentAsync(EditingFilament);
        IsFilamentEditorOpen = false;
        await ReloadAllAsync();
        Notify("Zapisano filament.");
    }

    [RelayCommand] private void CloseFilamentEditor() => IsFilamentEditorOpen = false;

    [RelayCommand]
    private void OpenNewPrinter()
    {
        EditingPrinter = new Printer { Manufacturer = "Bambu Lab", Model = "Nowa drukarka", PurchasePrice = 3000m, LifetimeHours = 5000m, MaintenanceCostPerHour = 0.50m, DefaultPowerWatts = 120m, IsEnclosed = true };
        IsPrinterEditorOpen = true;
    }

    [RelayCommand]
    private void EditPrinter(Printer? p)
    {
        if (p == null) return;
        EditingPrinter = new Printer
        {
            Id = p.Id, Manufacturer = p.Manufacturer, Model = p.Model, PurchasePrice = p.PurchasePrice,
            ResidualValue = p.ResidualValue, LifetimeHours = p.LifetimeHours, MaintenanceCostPerHour = p.MaintenanceCostPerHour,
            IsEnclosed = p.IsEnclosed, HasHeatedChamber = p.HasHeatedChamber, MaxChamberTemperature = p.MaxChamberTemperature,
            ChamberHeatingDeltaWatts = p.ChamberHeatingDeltaWatts, BuildVolumeX = p.BuildVolumeX, BuildVolumeY = p.BuildVolumeY,
            BuildVolumeZ = p.BuildVolumeZ, MaxNozzleTemperature = p.MaxNozzleTemperature, MaxFilaments = p.MaxFilaments,
            DefaultPowerWatts = p.DefaultPowerWatts, MultiNozzleEnabled = p.MultiNozzleEnabled,
            MultiNozzlePowerWatts = p.MultiNozzlePowerWatts, Notes = p.Notes,
            PowerProfiles = new ObservableCollection<PrinterPowerProfile>(p.PowerProfiles.Select(x => new PrinterPowerProfile { Id = x.Id, PrinterId = x.PrinterId, MaterialType = x.MaterialType, AveragePowerWatts = x.AveragePowerWatts })),
            AmsUnits = new ObservableCollection<PrinterAmsUnit>(p.AmsUnits.Select(x => new PrinterAmsUnit { Id = x.Id, PrinterId = x.PrinterId, UnitType = x.UnitType, FeedPowerWatts = x.FeedPowerWatts, DryingPowerWatts = x.DryingPowerWatts }))
        };
        IsPrinterEditorOpen = true;
    }

    [RelayCommand]
    private void AddEditingAmsUnit()
    {
        if (EditingPrinter == null) return;
        EditingPrinter.AmsUnits.Add(new PrinterAmsUnit { PrinterId = EditingPrinter.Id, UnitType = AmsUnitType.Ams2Pro, FeedPowerWatts = 12m, DryingPowerWatts = 80m });
    }

    [RelayCommand]
    private void RemoveEditingAmsUnit(PrinterAmsUnit? u)
    {
        if (EditingPrinter == null || u == null) return;
        EditingPrinter.AmsUnits.Remove(u);
    }

    [RelayCommand]
    private async Task SaveEditingPrinterAsync()
    {
        if (EditingPrinter == null) return;
        await Data.SavePrinterAsync(EditingPrinter);
        IsPrinterEditorOpen = false;
        await ReloadAllAsync();
        Notify("Zapisano drukarkę.");
    }

    [RelayCommand] private void ClosePrinterEditor() => IsPrinterEditorOpen = false;

    [RelayCommand]
    private void OpenNewCustomer()
    {
        EditingCustomer = new Customer { Name = "", IsCompany = true };
        IsCustomerEditorOpen = true;
    }

    [RelayCommand]
    private void EditCustomer(Customer? c)
    {
        if (c == null) return;
        EditingCustomer = new Customer
        {
            Id = c.Id, Name = c.Name, IsCompany = c.IsCompany, ContactPerson = c.ContactPerson,
            Nip = c.Nip, Street = c.Street, PostalCode = c.PostalCode, City = c.City,
            Email = c.Email, Phone = c.Phone, Notes = c.Notes
        };
        IsCustomerEditorOpen = true;
    }

    [RelayCommand]
    private async Task SaveEditingCustomerAsync()
    {
        if (EditingCustomer == null) return;
        await Data.SaveCustomerAsync(EditingCustomer);
        IsCustomerEditorOpen = false;
        await ReloadAllAsync();
        Notify("Zapisano klienta.");
    }

    [RelayCommand] private void CloseCustomerEditor() => IsCustomerEditorOpen = false;

    [RelayCommand]
    private async Task AddAllBambuPresetsAsync()
    {
        int added = 0;
        foreach (var preset in BambuLabPresets.Printers)
        {
            var candidate = BambuLabPresets.ToPrinter(preset);
            if (Printers.Any(p => string.Equals(p.DisplayName, candidate.DisplayName, StringComparison.OrdinalIgnoreCase)))
                continue;
            await Data.SavePrinterAsync(candidate);
            added++;
        }
        await ReloadAllAsync();
        Notify(added > 0 ? $"Dodano {added} presetów Bambu Lab." : "Wszystkie presety Bambu Lab są już dodane.");
    }

    [RelayCommand]
    private async Task DeleteFilamentAsync(Filament? f)
    {
        if (f == null) return;
        await Data.DeleteFilamentAsync(f.Id);
        await ReloadAllAsync();
    }

    [RelayCommand]
    private async Task DeletePrinterAsync(Printer? p)
    {
        if (p == null) return;
        await Data.DeletePrinterAsync(p.Id);
        await ReloadAllAsync();
    }

    [RelayCommand]
    private async Task DeleteCustomerAsync(Customer? c)
    {
        if (c == null) return;
        try
        {
            await Data.DeleteCustomerAsync(c.Id);
            await ReloadAllAsync();
        }
        catch (Exception ex) { Notify(ex.Message); }
    }

    // =========================================================================
    // HISTORIA
    // =========================================================================

    partial void OnHistorySearchChanged(string value) => ApplyHistoryFilter();
    partial void OnHistoryStatusFilterChanged(string value)
    {
        OnPropertyChanged(nameof(IsFilterAll));
        OnPropertyChanged(nameof(IsFilterDraft));
        OnPropertyChanged(nameof(IsFilterSent));
        OnPropertyChanged(nameof(IsFilterAccepted));
        OnPropertyChanged(nameof(IsFilterRejected));
        OnPropertyChanged(nameof(IsFilterCompleted));
        ApplyHistoryFilter();
    }

    [RelayCommand]
    private void SetHistoryFilter(string status) => HistoryStatusFilter = status;

    private void ApplyHistoryFilter()
    {
        var q = (HistorySearch ?? "").Trim();
        var list = Quotes.Where(x =>
            (HistoryStatusFilter == "Wszystkie" || string.Equals(x.Status.ToPolish(), HistoryStatusFilter, StringComparison.OrdinalIgnoreCase)) &&
            (string.IsNullOrEmpty(q) ||
             x.Number.Contains(q, StringComparison.OrdinalIgnoreCase) ||
             x.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ||
             (x.Customer?.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)));

        FilteredQuotes.Clear();
        foreach (var item in list) FilteredQuotes.Add(item);
    }

    [RelayCommand]
    private async Task OpenQuoteAsync(Quote? q)
    {
        if (q == null) return;
        var full = await Data.GetQuoteAsync(q.Id);
        if (full == null) return;
        LoadQuoteInstance(full);
        ActiveTabIndex = 0;
    }

    [RelayCommand]
    private async Task DeleteQuoteAsync(Quote? q)
    {
        if (q == null) return;
        await Data.DeleteQuoteAsync(q.Id);
        await ReloadAllAsync();
    }

    [RelayCommand]
    private async Task ClearAllQuotesAsync()
    {
        await Data.DeleteAllQuotesAsync();
        await ReloadAllAsync();
        Notify("Wyczyszczono wszystkie wyceny.");
    }

    // =========================================================================
    // USTAWIENIA I KOPIE ZAPASOWE
    // =========================================================================

    [RelayCommand]
    private async Task SaveSettingsAsync()
    {
        await Data.SaveSettingsAsync(Settings);
        Notify("Zapisano ustawienia.");
    }

    [RelayCommand]
    private async Task ExportBackupAsync()
    {
        var path = Path.Combine(FileSystem.CacheDirectory, $"Flow_Backup_{DateTime.Now:yyyyMMdd_HHmm}.flowbackup");
        await Backup.CreateBackupAsync(path);
        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = "Kopia zapasowa Flow",
            File = new ShareFile(path)
        });
    }

    [RelayCommand]
    private async Task ClearAllDataAsync()
    {
        await using (var ctx = FlowDbContext.Create())
        {
            await ctx.Database.ExecuteSqlRawAsync("""
                DELETE FROM "QuoteItemAmsUsages";
                DELETE FROM "FilamentUsages";
                DELETE FROM "QuoteItems";
                DELETE FROM "Quotes";
                DELETE FROM "PrinterAmsUnits";
                DELETE FROM "PrinterPowerProfiles";
                DELETE FROM "Printers";
                DELETE FROM "Filaments";
                DELETE FROM "Customers";
                DELETE FROM "QuantityDiscountTiers";
                DELETE FROM "CompanySettings";
                """);
        }
        DatabaseInitializer.Initialize();
        await ReloadAllAsync();
        await CreateNewQuoteAsync();
        Notify("Wyczyszczono wszystkie dane aplikacji.");
    }

    private void Notify(string message)
    {
        StatusMessage = message;
        IsToastVisible = true;
        _toastCts?.Cancel();
        _toastCts = new CancellationTokenSource();
        var token = _toastCts.Token;
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(3000, token);
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (!token.IsCancellationRequested)
                    {
                        IsToastVisible = false;
                        StatusMessage = "";
                    }
                });
            }
            catch (TaskCanceledException) { }
        });
    }
}
