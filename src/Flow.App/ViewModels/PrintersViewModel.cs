using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Flow.App.Controls;
using Flow.Core.Materials;
using Flow.Core.Models;
using Flow.Core.Presets;

namespace Flow.App.ViewModels;

public partial class PrintersViewModel : ObservableObject
{
    private readonly AppServices _services;
    private List<Printer> _all = [];

    public IReadOnlyList<string> MaterialTypeOptions => MaterialTypes.Names;
    public IReadOnlyList<string> ChamberFilterOptions { get; } = ["Wszystkie", "Komora grzana", "Zamknięta", "Otwarta"];
    public IReadOnlyList<AmsUnitType> AmsUnitTypeOptions => AmsUnitTypeExtensions.All;
    public IReadOnlyList<BambuPrinterPreset> BambuPresetOptions => BambuLabPresets.Printers;
    public ObservableCollection<Printer> Printers { get; } = [];

    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private string selectedChamberFilter = "Wszystkie";
    [ObservableProperty] private Printer? selectedPrinter;
    [ObservableProperty] private Printer? editingPrinter;
    [ObservableProperty] private string newProfileMaterial = "PLA";
    [ObservableProperty] private decimal newProfileWatts = 120m;

    public PrintersViewModel(AppServices services)
    {
        _services = services;
    }

    public async Task LoadAsync()
    {
        var selectedId = SelectedPrinter?.Id;
        _all = await _services.Data.GetPrintersAsync();
        ApplyFilter();
        if (selectedId != null)
            SelectedPrinter = Printers.FirstOrDefault(p => p.Id == selectedId);
        SelectedPrinter ??= Printers.FirstOrDefault();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();
    partial void OnSelectedChamberFilterChanged(string value) => ApplyFilter();

    private void ApplyFilter()
    {
        var q = SearchText.Trim();
        var filtered = _all.Where(p =>
            (SelectedChamberFilter == "Wszystkie" ||
             (SelectedChamberFilter == "Komora grzana" && p.HasHeatedChamber) ||
             (SelectedChamberFilter == "Zamknięta" && p.IsEnclosed && !p.HasHeatedChamber) ||
             (SelectedChamberFilter == "Otwarta" && !p.IsEnclosed && !p.HasHeatedChamber)) &&
            (string.IsNullOrEmpty(q) ||
             p.Manufacturer.Contains(q, StringComparison.OrdinalIgnoreCase) ||
             p.Model.Contains(q, StringComparison.OrdinalIgnoreCase)));

        Printers.Clear();
        foreach (var p in filtered) Printers.Add(p);
    }

    partial void OnSelectedPrinterChanged(Printer? value)
    {
        EditingPrinter = value == null ? null : Clone(value);
    }

    [RelayCommand]
    private void AddNew()
    {
        SelectedPrinter = null;
        EditingPrinter = new Printer
        {
            Manufacturer = "Bambu Lab",
            Model = "Nowa drukarka",
            PurchasePrice = 3000m,
            LifetimeHours = 5000m,
            MaintenanceCostPerHour = 0.50m,
            IsEnclosed = true,
            BuildVolumeX = 256,
            BuildVolumeY = 256,
            BuildVolumeZ = 256,
            MaxNozzleTemperature = 300,
            MaxFilaments = 4,
            DefaultPowerWatts = 120m,
            PowerProfiles =
            [
                new PrinterPowerProfile { MaterialType = "PLA", AveragePowerWatts = 110m },
                new PrinterPowerProfile { MaterialType = "PETG", AveragePowerWatts = 130m },
                new PrinterPowerProfile { MaterialType = "ABS", AveragePowerWatts = 180m },
            ]
        };
    }

    [RelayCommand]
    private async Task AddPresetAsync(BambuPrinterPreset? preset)
    {
        if (preset == null) return;
        var printer = BambuLabPresets.ToPrinter(preset);
        await _services.Data.SavePrinterAsync(printer);
        var savedId = printer.Id;
        await LoadAsync();
        SelectedPrinter = Printers.FirstOrDefault(p => p.Id == savedId);
        _services.RaiseCatalogChanged();
        _services.Notify($"Dodano preset: {printer.DisplayName}.");
    }

    [RelayCommand]
    private async Task AddAllPresetsAsync()
    {
        int added = 0;
        int? lastId = null;
        foreach (var preset in BambuLabPresets.Printers)
        {
            var candidate = BambuLabPresets.ToPrinter(preset);
            bool exists = _all.Any(p => string.Equals(p.DisplayName, candidate.DisplayName, StringComparison.OrdinalIgnoreCase));
            if (exists) continue;
            await _services.Data.SavePrinterAsync(candidate);
            lastId = candidate.Id;
            added++;
        }

        await LoadAsync();
        if (lastId != null)
            SelectedPrinter = Printers.FirstOrDefault(p => p.Id == lastId);
        _services.RaiseCatalogChanged();
        _services.Notify(added > 0
            ? $"Dodano {added} nowych presetów Bambu Lab."
            : "Wszystkie presety Bambu Lab znajdują się już na liście.");
    }

    [RelayCommand]
    private void AddPowerProfile()
    {
        if (EditingPrinter == null || string.IsNullOrWhiteSpace(NewProfileMaterial)) return;
        var existing = EditingPrinter.PowerProfiles.FirstOrDefault(p =>
            string.Equals(p.MaterialType, NewProfileMaterial, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            existing.AveragePowerWatts = NewProfileWatts;
        }
        else
        {
            EditingPrinter.PowerProfiles.Add(new PrinterPowerProfile
            {
                PrinterId = EditingPrinter.Id,
                MaterialType = NewProfileMaterial,
                AveragePowerWatts = NewProfileWatts
            });
        }
    }

    [RelayCommand]
    private void RemovePowerProfile(PrinterPowerProfile? profile)
    {
        if (EditingPrinter == null || profile == null) return;
        EditingPrinter.PowerProfiles.Remove(profile);
    }

    [RelayCommand]
    private void AddAmsUnit()
    {
        if (EditingPrinter == null) return;
        EditingPrinter.AmsUnits.Add(new PrinterAmsUnit
        {
            PrinterId = EditingPrinter.Id,
            UnitType = AmsUnitType.Ams,
            FeedPowerWatts = AmsUnitType.Ams.DefaultFeedWatts(),
            DryingPowerWatts = AmsUnitType.Ams.DefaultDryingWatts()
        });
    }

    [RelayCommand]
    private void RemoveAmsUnit(PrinterAmsUnit? unit)
    {
        if (EditingPrinter == null || unit == null) return;
        EditingPrinter.AmsUnits.Remove(unit);
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (EditingPrinter == null) return;
        if (string.IsNullOrWhiteSpace(EditingPrinter.Model))
        {
            _services.Notify("Podaj nazwę modelu drukarki.", isError: true);
            return;
        }
        if (EditingPrinter.LifetimeHours <= 0)
        {
            _services.Notify("Żywotność (godziny) musi być większa od zera.", isError: true);
            return;
        }
        if (EditingPrinter.HasHeatedChamber)
            EditingPrinter.IsEnclosed = true;

        await _services.Data.SavePrinterAsync(EditingPrinter);
        var savedId = EditingPrinter.Id;
        await LoadAsync();
        SelectedPrinter = Printers.FirstOrDefault(p => p.Id == savedId);
        _services.RaiseCatalogChanged();
        _services.Notify("Zapisano drukarkę.");
    }

    [RelayCommand]
    private void Duplicate()
    {
        if (EditingPrinter == null) return;
        var copy = Clone(EditingPrinter);
        copy.Id = 0;
        copy.Model = string.IsNullOrWhiteSpace(copy.Model) ? "Kopia" : $"{copy.Model} (kopia)";
        foreach (var p in copy.PowerProfiles)
        {
            p.Id = 0;
            p.PrinterId = 0;
        }
        foreach (var a in copy.AmsUnits)
        {
            a.Id = 0;
            a.PrinterId = 0;
        }
        SelectedPrinter = null;
        EditingPrinter = copy;
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (EditingPrinter == null || EditingPrinter.Id == 0)
        {
            EditingPrinter = SelectedPrinter == null ? null : Clone(SelectedPrinter);
            return;
        }
        var confirmed = FlowConfirmDialog.Confirm(
            "Usuwanie drukarki",
            $"Czy na pewno usunąć drukarkę „{EditingPrinter.DisplayName}”? Tej operacji nie można cofnąć.");
        if (!confirmed) return;

        await _services.Data.DeletePrinterAsync(EditingPrinter.Id);
        SelectedPrinter = null;
        EditingPrinter = null;
        await LoadAsync();
        _services.RaiseCatalogChanged();
        _services.Notify("Usunięto drukarkę.");
    }

    private static Printer Clone(Printer p) => new()
    {
        Id = p.Id,
        Manufacturer = p.Manufacturer,
        Model = p.Model,
        PurchasePrice = p.PurchasePrice,
        ResidualValue = p.ResidualValue,
        LifetimeHours = p.LifetimeHours,
        MaintenanceCostPerHour = p.MaintenanceCostPerHour,
        IsEnclosed = p.IsEnclosed,
        HasHeatedChamber = p.HasHeatedChamber,
        MaxChamberTemperature = p.MaxChamberTemperature,
        BuildVolumeX = p.BuildVolumeX,
        BuildVolumeY = p.BuildVolumeY,
        BuildVolumeZ = p.BuildVolumeZ,
        MaxNozzleTemperature = p.MaxNozzleTemperature,
        MaxFilaments = p.MaxFilaments,
        DefaultPowerWatts = p.DefaultPowerWatts,
        MultiNozzleEnabled = p.MultiNozzleEnabled,
        MultiNozzlePowerWatts = p.MultiNozzlePowerWatts,
        ChamberHeatingDeltaWatts = p.ChamberHeatingDeltaWatts,
        IdlePowerWatts = p.IdlePowerWatts,
        PeakPowerWatts = p.PeakPowerWatts,
        AvgPurgePerSwapGrams = p.AvgPurgePerSwapGrams,
        Notes = p.Notes,
        PowerProfiles = new ObservableCollection<PrinterPowerProfile>(
            p.PowerProfiles.Select(x => new PrinterPowerProfile
            {
                Id = x.Id,
                PrinterId = x.PrinterId,
                MaterialType = x.MaterialType,
                AveragePowerWatts = x.AveragePowerWatts
            })),
        AmsUnits = new ObservableCollection<PrinterAmsUnit>(
            p.AmsUnits.Select(x => new PrinterAmsUnit
            {
                Id = x.Id,
                PrinterId = x.PrinterId,
                UnitType = x.UnitType,
                FeedPowerWatts = x.FeedPowerWatts,
                DryingPowerWatts = x.DryingPowerWatts
            }))
    };
}
