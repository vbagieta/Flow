using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Flow.App.Controls;
using Flow.Core.Materials;
using Flow.Core.Models;

namespace Flow.App.ViewModels;

public sealed record ColorPreset(string Name, string Hex);

public partial class FilamentsViewModel : ObservableObject
{
    private readonly AppServices _services;
    private List<Filament> _all = [];

    public IReadOnlyList<string> MaterialTypeOptions => MaterialTypes.Names;
    public IReadOnlyList<string> FilterTypeOptions { get; } = ["Wszystkie", .. MaterialTypes.Names];

    public IReadOnlyList<ColorPreset> ColorPresets { get; } =
    [
        new("Biały", "#FFFFFF"),
        new("Kremowy", "#F5EBDC"),
        new("Jasnoszary", "#D1D5DB"),
        new("Cytrynowy", "#FDE047"),
        new("Żółty", "#EAB308"),
        new("Piaskowy", "#D6C29F"),
        new("Pomarańczowy", "#F97316"),
        new("Mandarynkowy", "#FB923C"),
        new("Limonkowy", "#84CC16"),
        new("Zielony", "#16A34A"),
        new("Ciemnozielony", "#14532D"),
        new("Koralowy", "#FB7185"),
        new("Różowy", "#F472B6"),
        new("Fuksja", "#D946EF"),
        new("Czerwony", "#DC2626"),
        new("Bordowy", "#7F1D1D"),
        new("Fioletowy", "#7C3AED"),
        new("Śliwkowy", "#581C87"),
        new("Turkusowy", "#14B8A6"),
        new("Błękitny", "#38BDF8"),
        new("Niebieski", "#2563EB"),
        new("Granatowy", "#1E3A8A"),
        new("Rdzawy", "#B45309"),
        new("Brązowy", "#78350F"),
        new("Oliwkowy", "#656D28"),
        new("Szary", "#9CA3AF"),
        new("Popielaty", "#6B7280"),
        new("Grafitowy", "#374151"),
        new("Antracytowy", "#1F2937"),
        new("Czarny", "#0B0D10"),
        new("Przezroczysty", "#00FFFFFF"),
    ];

    public ObservableCollection<Filament> Filaments { get; } = [];

    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private string selectedTypeFilter = "Wszystkie";
    [ObservableProperty] private Filament? selectedFilament;
    [ObservableProperty] private Filament? editingFilament;

    public FilamentsViewModel(AppServices services)
    {
        _services = services;
    }

    public async Task LoadAsync()
    {
        var selectedId = SelectedFilament?.Id;
        _all = await _services.Data.GetFilamentsAsync();
        ApplyFilter();
        if (selectedId != null)
            SelectedFilament = Filaments.FirstOrDefault(f => f.Id == selectedId);
        SelectedFilament ??= Filaments.FirstOrDefault();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();
    partial void OnSelectedTypeFilterChanged(string value) => ApplyFilter();

    partial void OnSelectedFilamentChanged(Filament? value)
    {
        EditingFilament = value == null ? null : Clone(value);
    }

    private void ApplyFilter()
    {
        var q = SearchText.Trim();
        var filtered = _all.Where(f =>
            (SelectedTypeFilter == "Wszystkie" || string.Equals(f.MaterialType, SelectedTypeFilter, StringComparison.OrdinalIgnoreCase)) &&
            (string.IsNullOrEmpty(q) ||
             f.Manufacturer.Contains(q, StringComparison.OrdinalIgnoreCase) ||
             f.Series.Contains(q, StringComparison.OrdinalIgnoreCase) ||
             f.MaterialType.Contains(q, StringComparison.OrdinalIgnoreCase) ||
             f.ColorName.Contains(q, StringComparison.OrdinalIgnoreCase)));

        Filaments.Clear();
        foreach (var f in filtered) Filaments.Add(f);
    }

    [RelayCommand]
    private void AddNew()
    {
        SelectedFilament = null;
        EditingFilament = new Filament
        {
            Manufacturer = "Bambu Lab",
            MaterialType = "PLA",
            Series = "PLA Basic",
            ColorName = "Czarny",
            ColorHex = "#111827",
            SpoolPrice = 89.99m,
            SpoolWeightGrams = 1000m,
            Density = 1.24m,
            Diameter = 1.75m
        };
    }

    [RelayCommand]
    private void ApplyColorPreset(ColorPreset? preset)
    {
        if (preset == null || EditingFilament == null) return;
        EditingFilament.ColorHex = preset.Hex;
        if (string.IsNullOrWhiteSpace(EditingFilament.ColorName) ||
            ColorPresets.Any(p => string.Equals(p.Name, EditingFilament.ColorName, StringComparison.OrdinalIgnoreCase)))
        {
            EditingFilament.ColorName = preset.Name;
        }
    }

    public void UpdateDensityForMaterialType()
    {
        if (EditingFilament == null) return;
        EditingFilament.Density = MaterialTypes.DensityFor(EditingFilament.MaterialType);
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (EditingFilament == null) return;
        if (string.IsNullOrWhiteSpace(EditingFilament.Manufacturer) && string.IsNullOrWhiteSpace(EditingFilament.MaterialType))
        {
            _services.Notify("Podaj producenta lub typ filamentu.", isError: true);
            return;
        }
        if (EditingFilament.SpoolWeightGrams <= 0)
        {
            _services.Notify("Waga szpuli musi być większa od zera.", isError: true);
            return;
        }

        await _services.Data.SaveFilamentAsync(EditingFilament);
        var savedId = EditingFilament.Id;
        await LoadAsync();
        SelectedFilament = Filaments.FirstOrDefault(f => f.Id == savedId);
        _services.RaiseCatalogChanged();
        _services.Notify("Zapisano filament.");
    }

    [RelayCommand]
    private async Task DuplicateAsync()
    {
        if (EditingFilament == null) return;
        var copy = Clone(EditingFilament);
        copy.Id = 0;
        copy.ColorName = string.IsNullOrWhiteSpace(copy.ColorName) ? "Kopia" : $"{copy.ColorName} (kopia)";
        SelectedFilament = null;
        EditingFilament = copy;
        await Task.CompletedTask;
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (EditingFilament == null || EditingFilament.Id == 0)
        {
            EditingFilament = SelectedFilament == null ? null : Clone(SelectedFilament);
            return;
        }
        var confirmed = FlowConfirmDialog.Confirm(
            "Usuwanie filamentu",
            $"Czy na pewno usunąć filament „{EditingFilament.DisplayName}”? Tej operacji nie można cofnąć.");
        if (!confirmed) return;

        await _services.Data.DeleteFilamentAsync(EditingFilament.Id);
        SelectedFilament = null;
        EditingFilament = null;
        await LoadAsync();
        _services.RaiseCatalogChanged();
        _services.Notify("Usunięto filament.");
    }

    private static Filament Clone(Filament f) => new()
    {
        Id = f.Id,
        Manufacturer = f.Manufacturer,
        Series = f.Series,
        MaterialType = f.MaterialType,
        ColorName = f.ColorName,
        ColorHex = f.ColorHex,
        SpoolPrice = f.SpoolPrice,
        SpoolWeightGrams = f.SpoolWeightGrams,
        Density = f.Density,
        Diameter = f.Diameter,
        Notes = f.Notes
    };
}
