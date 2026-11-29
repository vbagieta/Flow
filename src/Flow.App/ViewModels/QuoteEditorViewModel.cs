using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Flow.Core.Import;
using Flow.Core.Models;
using Flow.Core.Pricing;
using Flow.Infrastructure;
using Flow.Infrastructure.Data;
using Flow.Infrastructure.Files;
using Microsoft.Win32;

namespace Flow.App.ViewModels;

public partial class QuoteEditorViewModel : ObservableObject
{
    private readonly AppServices _services;
    private readonly Dictionary<string, ImportResult> _previewCache = [];
    private CompanySettings _settings = new();
    private bool _suppressRecalc;
    private bool _suppressPowerManualFlag;

    public event Action<ImportResult?>? PreviewModelChanged;
    public event Action? QuoteSaved;

    public IReadOnlyList<decimal> VatOptions { get; } = [23m, 0m];
    public IReadOnlyList<QuoteStatus> StatusOptions => QuoteStatusExtensions.All;

    public ObservableCollection<Filament> AvailableFilaments { get; } = [];
    public ObservableCollection<Printer> AvailablePrinters { get; } = [];
    public ObservableCollection<Customer> AvailableCustomers { get; } = [];

    [ObservableProperty] private Quote quote = new();
    [ObservableProperty] private string previewNumber = "";
    [ObservableProperty] private QuoteItem? selectedItem;
    [ObservableProperty] private Printer? selectedItemPrinter;
    [ObservableProperty] private Customer? selectedCustomer;
    [ObservableProperty] private QuoteCalculation calculation = new();
    [ObservableProperty] private ItemCalculation? selectedItemCalculation;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string importStatusText = "";
    [ObservableProperty] private bool isCostsTabActive = true;
    [ObservableProperty] private bool isDiscountsTabActive;
    [ObservableProperty] private bool isNotesTabActive;
    [ObservableProperty] private bool isParamsTabActive;
    [ObservableProperty] private decimal targetGrossTotal;
    [ObservableProperty] private bool isPrinterMissing;
    [ObservableProperty] private bool isFilamentMissing;
    [ObservableProperty] private string compatibilityWarningText = "";
    [ObservableProperty] private decimal effectivePrintPowerWatts;
    [ObservableProperty] private string effectivePrintPowerBreakdown = "";

    public QuoteEditorViewModel(AppServices services)
    {
        _services = services;
    }

    public async Task InitializeAsync()
    {
        await ReloadCatalogsAsync();
        await CreateNewQuoteAsync();
    }

    public async Task ReloadCatalogsAsync()
    {
        _settings = await _services.Data.GetSettingsAsync();

        var filaments = await _services.Data.GetFilamentsAsync();
        AvailableFilaments.Clear();
        foreach (var f in filaments) AvailableFilaments.Add(f);

        var printers = await _services.Data.GetPrintersAsync();
        AvailablePrinters.Clear();
        foreach (var p in printers) AvailablePrinters.Add(p);

        var customers = await _services.Data.GetCustomersAsync();
        AvailableCustomers.Clear();
        foreach (var c in customers) AvailableCustomers.Add(c);

        // Odśwież powiązanie wybranego klienta i drukarki
        if (Quote.CustomerId != null)
            SelectedCustomer = AvailableCustomers.FirstOrDefault(c => c.Id == Quote.CustomerId);
        SyncSelectedPrinterFromItem();
    }

    [RelayCommand]
    public async Task CreateNewQuoteAsync()
    {
        _settings = await _services.Data.GetSettingsAsync();
        var q = DataService.NewQuote(_settings);
        LoadQuoteInstance(q);
        PreviewNumber = await _services.Data.PeekNextNumberAsync(q.CreatedAt);
    }

    public async Task OpenQuoteByIdAsync(int id)
    {
        var q = await _services.Data.GetQuoteAsync(id);
        if (q == null)
        {
            _services.Notify("Nie znaleziono wyceny.", isError: true);
            return;
        }
        LoadQuoteInstance(q);
    }

    public void LoadQuoteInstance(Quote q)
    {
        DetachQuoteHandlers(Quote);
        _suppressRecalc = true;
        Quote = q;
        AttachQuoteHandlers(Quote);

        SelectedCustomer = q.CustomerId != null
            ? AvailableCustomers.FirstOrDefault(c => c.Id == q.CustomerId)
            : null;
        PreviewNumber = q.Sequence > 0 ? q.Number : "";
        _suppressRecalc = false;

        SelectedItem = q.Items.FirstOrDefault();
        Recalculate();
    }

    // ------------------------------------------------------------------
    // Subskrypcje zmian dla przeliczania na żywo
    // ------------------------------------------------------------------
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
        item.FilamentUsages.CollectionChanged += OnUsagesCollectionChanged;
        foreach (var u in item.FilamentUsages) u.PropertyChanged += OnUsagePropertyChanged;
        item.AmsUsages.CollectionChanged += OnAmsCollectionChanged;
        foreach (var a in item.AmsUsages) a.PropertyChanged += OnAmsPropertyChanged;
    }

    private void DetachItemHandlers(QuoteItem item)
    {
        item.PropertyChanged -= OnItemPropertyChanged;
        item.FilamentUsages.CollectionChanged -= OnUsagesCollectionChanged;
        foreach (var u in item.FilamentUsages) u.PropertyChanged -= OnUsagePropertyChanged;
        item.AmsUsages.CollectionChanged -= OnAmsCollectionChanged;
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
        if (e.PropertyName is nameof(QuoteItem.CachedNetTotal)
            or nameof(QuoteItem.HasConfigurationWarning)
            or nameof(QuoteItem.ConfigurationWarningTooltip))
            return;

        if (s is QuoteItem item)
        {
            if (e.PropertyName == nameof(QuoteItem.PrinterPowerWatts) && !_suppressPowerManualFlag)
                item.IsPowerWattsManual = true;

            if (e.PropertyName == nameof(QuoteItem.Quantity) && _settings.ApplyQuantityDiscountsByDefault)
            {
                var autoDiscount = _settings.GetQuantityDiscount(item.Quantity);
                if (item.QuantityDiscountPercent != autoDiscount)
                    item.QuantityDiscountPercent = autoDiscount;
            }
        }
        Recalculate();
    }

    private void OnUsagesCollectionChanged(object? s, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems != null) foreach (FilamentUsage u in e.OldItems) u.PropertyChanged -= OnUsagePropertyChanged;
        if (e.NewItems != null) foreach (FilamentUsage u in e.NewItems) u.PropertyChanged += OnUsagePropertyChanged;
        UpdatePowerWattsForSelectedItem();
        Recalculate();
    }

    private void OnUsagePropertyChanged(object? s, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FilamentUsage.MaterialType))
            UpdatePowerWattsForSelectedItem();
        Recalculate();
    }

    private void OnAmsCollectionChanged(object? s, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems != null) foreach (QuoteItemAmsUsage a in e.OldItems) a.PropertyChanged -= OnAmsPropertyChanged;
        if (e.NewItems != null) foreach (QuoteItemAmsUsage a in e.NewItems) a.PropertyChanged += OnAmsPropertyChanged;
        if (SelectedItem != null)
            SelectedItem.GetType(); // no-op; triggers OnPropertyChanged below if needed
        Recalculate();
    }

    private void OnAmsPropertyChanged(object? s, PropertyChangedEventArgs e)
    {
        Recalculate();
    }

    partial void OnSelectedCustomerChanged(Customer? value)
    {
        if (_suppressRecalc) return;
        Quote.CustomerId = value?.Id;
        Quote.Customer = value;
    }

    partial void OnSelectedItemChanged(QuoteItem? value)
    {
        SyncSelectedPrinterFromItem();
        Recalculate();
        _ = UpdatePreviewForSelectedItemAsync();
    }

    partial void OnSelectedItemPrinterChanged(Printer? value)
    {
        if (_suppressRecalc || SelectedItem == null) return;
        if (value == null) return;
        if (SelectedItem.PrinterId == value.Id && SelectedItem.PrinterName == value.DisplayName) return;
        _suppressPowerManualFlag = true;
        try
        {
            PricingEngine.ApplyPrinter(SelectedItem, value);
        }
        finally
        {
            _suppressPowerManualFlag = false;
        }
        Recalculate();
    }

    private void SyncSelectedPrinterFromItem()
    {
        _suppressRecalc = true;
        SelectedItemPrinter = SelectedItem?.PrinterId != null
            ? AvailablePrinters.FirstOrDefault(p => p.Id == SelectedItem.PrinterId)
            : null;
        _suppressRecalc = false;
    }

    private void UpdatePowerWattsForSelectedItem()
    {
        if (SelectedItem == null || SelectedItemPrinter == null) return;
        if (SelectedItem.IsPowerWattsManual) return;

        _suppressPowerManualFlag = true;
        try
        {
            SelectedItem.PrinterPowerWatts = PricingEngine.ResolvePowerWatts(
                SelectedItemPrinter, SelectedItem.FilamentUsages.Select(u => u.MaterialType));
            if (SelectedItem.PrinterHasHeatedChamber)
                SelectedItem.UseHeatedChamber = SelectedItem.FilamentUsages.Any(u => Flow.Core.Presets.BambuLabPresets.IsHighTempEngineering(u.MaterialType));
        }
        finally
        {
            _suppressPowerManualFlag = false;
        }
    }

    [RelayCommand]
    private void ResetPowerWattsToAuto()
    {
        if (SelectedItem == null) return;
        SelectedItem.IsPowerWattsManual = false;
        UpdatePowerWattsForSelectedItem();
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
        decimal neededDiscount = Math.Max(0m, itemsNet + packaging + shipping - targetNet);

        Quote.UseOrderDiscountAmount = true;
        Quote.DiscountAmount = PricingEngine.Round2(Math.Min(itemsNet, neededDiscount));
        Recalculate();
    }

    public void Recalculate()
    {
        if (_suppressRecalc) return;
        var calc = PricingEngine.Calculate(Quote);
        Calculation = calc;

        foreach (var ic in calc.Items)
        {
            ic.Item.CachedNetTotal = ic.NetTotal;
            bool missingPrinter = ic.Item.PrinterId == null && string.IsNullOrEmpty(ic.Item.PrinterName);
            bool missingFilament = ic.Item.FilamentUsages.Count == 0 ||
                                   ic.Item.FilamentUsages.Any(u => u.FilamentId == null && string.IsNullOrEmpty(u.FilamentName));
            ic.Item.HasConfigurationWarning = missingPrinter || missingFilament || ic.Warnings.Count > 0;
            ic.Item.ConfigurationWarningTooltip = ic.Warnings.Count > 0
                ? string.Join("\n", ic.Warnings)
                : "";
        }

        SelectedItemCalculation = SelectedItem != null
            ? calc.Items.FirstOrDefault(x => ReferenceEquals(x.Item, SelectedItem))
            : null;

        IsPrinterMissing = SelectedItem != null && SelectedItem.PrinterId == null && string.IsNullOrEmpty(SelectedItem.PrinterName);
        IsFilamentMissing = SelectedItem != null && (SelectedItem.FilamentUsages.Count == 0 ||
            SelectedItem.FilamentUsages.Any(u => u.FilamentId == null && string.IsNullOrEmpty(u.FilamentName)));

        var compat = SelectedItemCalculation?.Warnings
            .Where(w => !w.Contains("drukarki", StringComparison.OrdinalIgnoreCase) &&
                        !w.Contains("filamentu", StringComparison.OrdinalIgnoreCase) &&
                        !w.Contains("czasu druku", StringComparison.OrdinalIgnoreCase))
            .ToList() ?? [];
        CompatibilityWarningText = string.Join(" ", compat);

        if (SelectedItem != null)
        {
            decimal baseW = Math.Max(0, SelectedItem.PrinterPowerWatts);
            decimal chamberW = SelectedItem.PrinterHasHeatedChamber && SelectedItem.UseHeatedChamber
                ? Math.Max(0, SelectedItem.PrinterChamberHeatingDeltaWatts) : 0m;
            decimal multiW = SelectedItem.PrinterMultiNozzleEnabled && SelectedItem.UseMultiNozzle
                ? Math.Max(0, SelectedItem.PrinterMultiNozzlePowerWatts) : 0m;
            decimal amsW = SelectedItem.AmsUsages.Where(a => a.IsFeedEnabled).Sum(a => Math.Max(0, a.FeedPowerWatts));
            decimal extraW = chamberW + multiW + amsW;
            decimal totalW = baseW + extraW;
            EffectivePrintPowerWatts = totalW;
            EffectivePrintPowerBreakdown = extraW > 0
                ? $"Bazowa: {baseW:0.#} W + Dodatki: {extraW:0.#} W = Łącznie: {totalW:0.#} W"
                : $"Bazowa: {baseW:0.#} W = Łącznie: {totalW:0.#} W";
        }
        else
        {
            EffectivePrintPowerWatts = 0m;
            EffectivePrintPowerBreakdown = "";
        }

        Quote.TotalNet = calc.TotalNet;
        Quote.TotalGross = calc.TotalGross;
        Quote.TotalCost = calc.TotalCost;
    }

    // ------------------------------------------------------------------
    // Pozycje i filamenty
    // ------------------------------------------------------------------
    [RelayCommand]
    private void AddManualItem()
    {
        var defaultPrinter = AvailablePrinters.FirstOrDefault();
        var defaultFilament = AvailableFilaments.FirstOrDefault();
        var item = new QuoteItem
        {
            Name = $"Wydruk {Quote.Items.Count + 1}",
            Quantity = 1,
            PiecesPerPrint = 1,
            PrintTimeMinutes = 60,
            PrepMinutes = _settings.DefaultPrepMinutes,
            PostProcessMinutesPerPiece = _settings.DefaultPostProcessMinutesPerPiece,
        };
        if (defaultFilament != null)
        {
            var usage = new FilamentUsage { Grams = 50 };
            usage.ApplyFilament(defaultFilament);
            item.FilamentUsages.Add(usage);
        }
        PricingEngine.ApplyPrinter(item, defaultPrinter);

        Quote.Items.Add(item);
        SelectedItem = item;
        Recalculate();
    }

    [RelayCommand]
    private void RemoveItem(QuoteItem? item)
    {
        var target = item ?? SelectedItem;
        if (target == null) return;
        var idx = Quote.Items.IndexOf(target);
        Quote.Items.Remove(target);
        if (ReferenceEquals(SelectedItem, target) || SelectedItem == null)
            SelectedItem = Quote.Items.Count > 0 ? Quote.Items[Math.Clamp(idx - 1, 0, Quote.Items.Count - 1)] : null;
        Recalculate();
    }

    [RelayCommand]
    private void DuplicateItem(QuoteItem? item)
    {
        var src = item ?? SelectedItem;
        if (src == null) return;
        var copy = new QuoteItem
        {
            Name = $"{src.Name} (kopia)",
            Description = src.Description,
            Quantity = src.Quantity,
            PiecesPerPrint = src.PiecesPerPrint,
            PrintTimeMinutes = src.PrintTimeMinutes,
            PrepMinutes = src.PrepMinutes,
            PostProcessMinutesPerPiece = src.PostProcessMinutesPerPiece,
            ExtraCostPerPiece = src.ExtraCostPerPiece,
            ExtraCostDescription = src.ExtraCostDescription,
            QuantityDiscountPercent = src.QuantityDiscountPercent,
            PrinterId = src.PrinterId,
            PrinterName = src.PrinterName,
            PrinterAmortizationPerHour = src.PrinterAmortizationPerHour,
            PrinterMaintenancePerHour = src.PrinterMaintenancePerHour,
            PrinterPowerWatts = src.PrinterPowerWatts,
            PrinterIsEnclosed = src.PrinterIsEnclosed,
            PrinterHasHeatedChamber = src.PrinterHasHeatedChamber,
            UseHeatedChamber = src.UseHeatedChamber,
            HeatedChamberPowerWatts = src.HeatedChamberPowerWatts,
            PrinterChamberHeatingDeltaWatts = src.PrinterChamberHeatingDeltaWatts,
            IsPowerWattsManual = src.IsPowerWattsManual,
            PrinterMultiNozzleEnabled = src.PrinterMultiNozzleEnabled,
            PrinterMultiNozzlePowerWatts = src.PrinterMultiNozzlePowerWatts,
            UseMultiNozzle = src.UseMultiNozzle,
            UseExternalDrying = src.UseExternalDrying,
            DryingHours = src.DryingHours,
            DryingPowerWatts = src.DryingPowerWatts,
            SourceFileName = src.SourceFileName,
            StoredFileName = src.StoredFileName,
            SlicerName = src.SlicerName
        };
        foreach (var u in src.FilamentUsages)
        {
            copy.FilamentUsages.Add(new FilamentUsage
            {
                FilamentId = u.FilamentId,
                FilamentName = u.FilamentName,
                MaterialType = u.MaterialType,
                ColorHex = u.ColorHex,
                PricePerKg = u.PricePerKg,
                Grams = u.Grams
            });
        }
        foreach (var a in src.AmsUsages)
        {
            copy.AmsUsages.Add(new QuoteItemAmsUsage
            {
                SortOrder = a.SortOrder,
                UnitName = a.UnitName,
                UnitType = a.UnitType,
                FeedPowerWatts = a.FeedPowerWatts,
                DryingPowerWatts = a.DryingPowerWatts,
                IsFeedEnabled = a.IsFeedEnabled,
                IsDryingEnabled = a.IsDryingEnabled,
                DryingHours = a.DryingHours
            });
        }
        Quote.Items.Add(copy);
        SelectedItem = copy;
        Recalculate();
    }

    [RelayCommand]
    private void AddFilamentUsage()
    {
        if (SelectedItem == null) return;
        var u = new FilamentUsage { Grams = 20 };
        var first = AvailableFilaments.FirstOrDefault();
        if (first != null) u.ApplyFilament(first);
        SelectedItem.FilamentUsages.Add(u);
        UpdatePowerWattsForSelectedItem();
        Recalculate();
    }

    [RelayCommand]
    private void RemoveFilamentUsage(FilamentUsage? usage)
    {
        if (SelectedItem == null || usage == null) return;
        SelectedItem.FilamentUsages.Remove(usage);
        UpdatePowerWattsForSelectedItem();
        Recalculate();
    }

    public void SelectFilamentForUsage(FilamentUsage usage, Filament? filament)
    {
        if (filament == null) return;
        usage.ApplyFilament(filament);
        UpdatePowerWattsForSelectedItem();
        Recalculate();
    }

    [RelayCommand]
    private void ClearCustomer() => SelectedCustomer = null;

    [RelayCommand]
    private void ApplyRecommendedQuantityDiscount()
    {
        if (SelectedItem == null) return;
        SelectedItem.QuantityDiscountPercent = _settings.GetQuantityDiscount(SelectedItem.Quantity);
        Recalculate();
    }

    // ------------------------------------------------------------------
    // Import plików G-code / 3MF / STL i podgląd 3D
    // ------------------------------------------------------------------
    [RelayCommand]
    private async Task ImportFileToNewItemAsync() => await PickAndImportAsync(addNewItem: true);

    [RelayCommand]
    private async Task ImportFileToSelectedItemAsync() => await PickAndImportAsync(addNewItem: SelectedItem == null);

    private async Task PickAndImportAsync(bool addNewItem)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Importuj plik G-code, 3MF lub STL",
            Filter = ModelImporter.FileDialogFilter,
            Multiselect = addNewItem
        };
        if (dlg.ShowDialog() != true) return;
        foreach (var file in dlg.FileNames)
            await ImportFilePathAsync(file, addNewItem);
    }

    public async Task ImportFilePathAsync(string path, bool addNewItem)
    {
        if (!ModelImporter.IsSupported(path))
        {
            _services.Notify($"Nieobsługiwany format pliku: {Path.GetFileName(path)}", isError: true);
            return;
        }

        IsBusy = true;
        ImportStatusText = $"Wczytywanie {Path.GetFileName(path)}...";
        try
        {
            var result = await Task.Run(() => ModelImporter.Import(path));
            var storedName = await Task.Run(() => FileStorageService.StoreFile(path));
            _previewCache[storedName] = result;

            QuoteItem target;
            if (addNewItem || SelectedItem == null)
            {
                target = new QuoteItem
                {
                    Quantity = 1,
                    PiecesPerPrint = 1,
                    PrepMinutes = _settings.DefaultPrepMinutes,
                    PostProcessMinutesPerPiece = _settings.DefaultPostProcessMinutesPerPiece,
                };
                PricingEngine.ApplyPrinter(target, AvailablePrinters.FirstOrDefault());
                Quote.Items.Add(target);
            }
            else
            {
                target = SelectedItem;
            }

            target.Name = CleanModelName(result.FileName);
            target.SourceFileName = result.FileName;
            target.StoredFileName = storedName;
            target.SlicerName = result.SlicerName ?? "";

            if (result.PrintTimeMinutes is > 0)
                target.PrintTimeMinutes = Math.Round(result.PrintTimeMinutes.Value, 1);

            if (result.Filaments.Count > 0)
            {
                target.FilamentUsages.Clear();
                foreach (var imp in result.Filaments)
                {
                    var matched = MatchFilament(imp);
                    var usage = new FilamentUsage { Grams = imp.Grams };
                    if (matched != null)
                    {
                        usage.ApplyFilament(matched);
                    }
                    else
                    {
                        usage.FilamentName = string.IsNullOrWhiteSpace(imp.MaterialType)
                            ? $"Filament #{imp.Index + 1}"
                            : $"{imp.MaterialType} (z pliku)";
                        usage.MaterialType = imp.MaterialType ?? "PLA";
                        usage.ColorHex = imp.ColorHex ?? "#94A3B8";
                        usage.PricePerKg = AvailableFilaments.FirstOrDefault()?.PricePerKg ?? 90m;
                    }
                    target.FilamentUsages.Add(usage);
                }
            }

            // Odśwież pobór mocy drukarki dla dopasowanych materiałów
            var printer = target.PrinterId != null
                ? AvailablePrinters.FirstOrDefault(p => p.Id == target.PrinterId)
                : AvailablePrinters.FirstOrDefault();
            if (printer != null) PricingEngine.ApplyPrinter(target, printer);

            SelectedItem = target;
            SyncSelectedPrinterFromItem();
            Recalculate();
            PreviewModelChanged?.Invoke(result);

            if (result.Warnings.Count > 0)
                _services.Notify($"{result.FileName}: {result.Warnings[0]}");
            else
                _services.Notify($"Zaimportowano {result.FileName} ({result.TotalGrams:0.#} g, {result.PrintTimeMinutes:0} min).");
        }
        catch (Exception ex)
        {
            _services.Notify("Błąd importu pliku: " + ex.Message, isError: true);
        }
        finally
        {
            IsBusy = false;
            ImportStatusText = "";
        }
    }

    private async Task UpdatePreviewForSelectedItemAsync()
    {
        var item = SelectedItem;
        if (item == null || string.IsNullOrEmpty(item.StoredFileName))
        {
            PreviewModelChanged?.Invoke(null);
            return;
        }

        if (_previewCache.TryGetValue(item.StoredFileName, out var cached))
        {
            PreviewModelChanged?.Invoke(cached);
            return;
        }

        var path = FileStorageService.ResolvePath(item.StoredFileName);
        if (path == null)
        {
            PreviewModelChanged?.Invoke(null);
            return;
        }

        try
        {
            var loaded = await Task.Run(() => ModelImporter.Import(path));
            _previewCache[item.StoredFileName] = loaded;
            if (ReferenceEquals(SelectedItem, item))
                PreviewModelChanged?.Invoke(loaded);
        }
        catch
        {
            PreviewModelChanged?.Invoke(null);
        }
    }

    private Filament? MatchFilament(ImportedFilament imp)
    {
        if (AvailableFilaments.Count == 0) return null;
        var type = imp.MaterialType?.Trim();
        var candidates = string.IsNullOrEmpty(type)
            ? AvailableFilaments.ToList()
            : AvailableFilaments.Where(f =>
                string.Equals(f.MaterialType, type, StringComparison.OrdinalIgnoreCase) ||
                type.StartsWith(f.MaterialType, StringComparison.OrdinalIgnoreCase)).ToList();

        if (candidates.Count == 0) candidates = AvailableFilaments.ToList();
        if (string.IsNullOrEmpty(imp.ColorHex)) return candidates[0];

        if (!TryHexToRgb(imp.ColorHex, out var r1, out var g1, out var b1)) return candidates[0];

        return candidates.OrderBy(f =>
        {
            if (!TryHexToRgb(f.ColorHex, out var r2, out var g2, out var b2)) return int.MaxValue;
            int dr = r1 - r2, dg = g1 - g2, db = b1 - b2;
            return dr * dr + dg * dg + db * db;
        }).First();
    }

    private static bool TryHexToRgb(string? hex, out int r, out int g, out int b)
    {
        r = g = b = 0;
        if (string.IsNullOrWhiteSpace(hex)) return false;
        try
        {
            var c = (Color)ColorConverter.ConvertFromString(hex.StartsWith('#') ? hex : "#" + hex);
            r = c.R; g = c.G; b = c.B;
            return true;
        }
        catch { return false; }
    }

    private static string CleanModelName(string fileName)
    {
        var name = fileName;
        if (name.EndsWith(".gcode.3mf", StringComparison.OrdinalIgnoreCase))
            name = name[..^".gcode.3mf".Length];
        else
            name = Path.GetFileNameWithoutExtension(name);
        return name.Replace('_', ' ').Trim();
    }

    // ------------------------------------------------------------------
    // Zapis i eksport PDF
    // ------------------------------------------------------------------
    [RelayCommand]
    public async Task<bool> SaveAsync()
    {
        if (Quote.Items.Count == 0)
        {
            _services.Notify("Dodaj przynajmniej jedną pozycję przed zapisaniem wyceny.", isError: true);
            return false;
        }

        var parts = (PreviewNumber ?? "").Trim().Split('/');
        if (parts.Length != 3
            || !int.TryParse(parts[0], out int year) || year < 2000 || year > 2100
            || !int.TryParse(parts[1], out int month) || month < 1 || month > 12
            || !int.TryParse(parts[2], out int seq) || seq < 1)
        {
            _services.Notify("Nieprawidłowy numer wyceny. Użyj formatu RRRR/MM/NNN (np. 2026/11/001).", isError: true);
            return false;
        }

        if (await _services.Data.IsQuoteNumberTakenAsync(year, month, seq, Quote.Id))
        {
            _services.Notify($"Wycena o numerze {Quote.FormatNumber(year, month, seq)} już istnieje.", isError: true);
            return false;
        }

        Quote.Year = year;
        Quote.Month = month;
        Quote.Sequence = seq;

        Recalculate();
        await _services.Data.SaveQuoteAsync(Quote);
        PreviewNumber = Quote.Number;
        QuoteSaved?.Invoke();
        _services.Notify($"Zapisano wycenę {Quote.Number}.");
        return true;
    }

    [RelayCommand]
    private async Task ExportClientPdfAsync() => await ExportPdfAsync(isInternal: false);

    [RelayCommand]
    private async Task ExportInternalPdfAsync() => await ExportPdfAsync(isInternal: true);

    private async Task ExportPdfAsync(bool isInternal)
    {
        if (Quote.Items.Count == 0)
        {
            _services.Notify("Wycena nie zawiera żadnych pozycji.", isError: true);
            return;
        }

        // Jeśli wycena nie ma jeszcze numeru, zapisujemy ją, by numer ROK/MIESIĄC/NUMER był spójny na PDF
        if (Quote.Sequence == 0)
        {
            if (!await SaveAsync()) return;
        }
        else
        {
            Recalculate();
        }

        _settings = await _services.Data.GetSettingsAsync();
        var defaultDir = AppPaths.DefaultPdfDir;
        Directory.CreateDirectory(defaultDir);
        var suffix = isInternal ? "wewnetrzny" : "oferta";
        var dlg = new SaveFileDialog
        {
            Title = isInternal ? "Zapisz PDF wewnętrzny" : "Zapisz PDF dla klienta",
            Filter = "Plik PDF (*.pdf)|*.pdf",
            DefaultExt = ".pdf",
            InitialDirectory = defaultDir,
            FileName = $"Flow_{Quote.FileSafeNumber}_{suffix}.pdf"
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            if (isInternal) _services.Pdf.GenerateInternalPdf(Quote, Calculation, _settings, dlg.FileName);
            else _services.Pdf.GenerateClientPdf(Quote, Calculation, _settings, dlg.FileName);

            _services.Notify($"Wygenerowano PDF: {Path.GetFileName(dlg.FileName)}");
            AppServices.OpenWithDefaultApp(dlg.FileName);
        }
        catch (Exception ex)
        {
            _services.Notify("Błąd generowania PDF: " + ex.Message, isError: true);
        }
    }
}
