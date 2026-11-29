using CommunityToolkit.Mvvm.ComponentModel;

namespace Flow.Core.Models;

public partial class Filament : ObservableObject
{
    public int Id { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    private string manufacturer = "";

    /// <summary>Seria / linia produktu, np. "PLA Basic", "PETG HF".</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    private string series = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    private string materialType = "PLA";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    private string colorName = "";

    [ObservableProperty]
    private string colorHex = "#FFFFFF";

    /// <summary>Cena brutto/netto za szpulę (PLN) – tak jak kupujesz.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PricePerKg))]
    private decimal spoolPrice;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PricePerKg))]
    private decimal spoolWeightGrams = 1000m;

    /// <summary>Gęstość g/cm³ – do przeliczania długości filamentu na masę.</summary>
    [ObservableProperty]
    private decimal density = 1.24m;

    [ObservableProperty]
    private decimal diameter = 1.75m;

    [ObservableProperty]
    private string notes = "";

    public decimal PricePerKg => SpoolWeightGrams > 0 ? SpoolPrice / SpoolWeightGrams * 1000m : 0m;

    public string DisplayName
    {
        get
        {
            var name = string.Join(' ', new[] { Manufacturer, string.IsNullOrWhiteSpace(Series) ? MaterialType : Series }
                .Where(s => !string.IsNullOrWhiteSpace(s)));
            return string.IsNullOrWhiteSpace(ColorName) ? name : $"{name} – {ColorName}";
        }
    }

    public override string ToString() => DisplayName;
}
