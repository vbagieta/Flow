using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations.Schema;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Flow.Core.Models;

public partial class QuoteItem : ObservableObject
{
    public int Id { get; set; }
    public int QuoteId { get; set; }
    public int SortOrder { get; set; }

    [ObservableProperty] private string name = "Nowa pozycja";
    [ObservableProperty] private string description = "";

    /// <summary>Liczba zamówionych sztuk.</summary>
    [ObservableProperty] private int quantity = 1;

    /// <summary>Ile sztuk powstaje w jednym wydruku (na jednym stole).</summary>
    [ObservableProperty] private int piecesPerPrint = 1;

    /// <summary>Czas jednego wydruku w minutach.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PrintHours), nameof(PrintMinutes))]
    private decimal printTimeMinutes;

    /// <summary>Jednorazowy czas przygotowania (modelowanie, slicing) w minutach.</summary>
    [ObservableProperty] private decimal prepMinutes;

    /// <summary>Czas obróbki jednej sztuki (zdjęcie podpór, szlifowanie) w minutach.</summary>
    [ObservableProperty] private decimal postProcessMinutesPerPiece;

    /// <summary>Dodatkowe koszty na sztukę (wkładki, magnesy, farba…).</summary>
    [ObservableProperty] private decimal extraCostPerPiece;
    [ObservableProperty] private string extraCostDescription = "";

    /// <summary>Rabat ilościowy na pozycję (%).</summary>
    [ObservableProperty] private decimal quantityDiscountPercent;

    // ---- Drukarka (z kopią parametrów, by historia się nie zmieniała) ----
    [ObservableProperty] private int? printerId;
    [ObservableProperty] private string printerName = "";
    [ObservableProperty] private decimal printerAmortizationPerHour;
    [ObservableProperty] private decimal printerMaintenancePerHour;
    [ObservableProperty] private decimal printerPowerWatts;
    [ObservableProperty] private bool printerIsEnclosed;
    [ObservableProperty] private bool printerHasHeatedChamber;
    [ObservableProperty] private bool useHeatedChamber;
    [ObservableProperty] private decimal heatedChamberPowerWatts;
    [ObservableProperty] private decimal printerChamberHeatingDeltaWatts;
    [ObservableProperty] private bool isPowerWattsManual;
    [ObservableProperty] private bool printerMultiNozzleEnabled;
    [ObservableProperty] private decimal printerMultiNozzlePowerWatts;
    [ObservableProperty] private bool useMultiNozzle;

    // ---- Zewnętrzne suszenie filamentu ----
    [ObservableProperty] private bool useExternalDrying;
    [ObservableProperty] private decimal dryingHours = 4m;
    [ObservableProperty] private decimal dryingPowerWatts = 60m;

    // ---- Plik źródłowy (G-code / 3MF / STL) ----
    [ObservableProperty] private string sourceFileName = "";
    /// <summary>Nazwa pliku w katalogu danych aplikacji (Files\).</summary>
    [ObservableProperty] private string storedFileName = "";
    [ObservableProperty] private string slicerName = "";

    public ObservableCollection<FilamentUsage> FilamentUsages { get; set; } = [];
    public ObservableCollection<QuoteItemAmsUsage> AmsUsages { get; set; } = [];

    [NotMapped]
    public bool HasAmsUnits => AmsUsages.Count > 0;

    [NotMapped]
    public int PrintHours
    {
        get => (int)(PrintTimeMinutes / 60m);
        set => PrintTimeMinutes = Math.Max(0, value) * 60m + PrintMinutes;
    }

    [NotMapped]
    public int PrintMinutes
    {
        get => (int)(PrintTimeMinutes % 60m);
        set => PrintTimeMinutes = PrintHours * 60m + Math.Clamp(value, 0, 59);
    }

    [NotMapped]
    public bool HasSourceFile => !string.IsNullOrEmpty(StoredFileName);

    [ObservableProperty]
    [property: NotMapped]
    private decimal cachedNetTotal;

    [ObservableProperty]
    [property: NotMapped]
    private bool hasConfigurationWarning;

    [ObservableProperty]
    [property: NotMapped]
    private string configurationWarningTooltip = "";

    partial void OnStoredFileNameChanged(string value) => OnPropertyChanged(nameof(HasSourceFile));
}

/// <summary>Migawka jednostki AMS przypisanej do pozycji wyceny.</summary>
public partial class QuoteItemAmsUsage : ObservableObject
{
    public int Id { get; set; }
    public int QuoteItemId { get; set; }
    public int SortOrder { get; set; }

    [ObservableProperty] private string unitName = "";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SupportsDrying))]
    private AmsUnitType unitType = AmsUnitType.Ams;

    [ObservableProperty] private decimal feedPowerWatts = 12m;
    [ObservableProperty] private decimal dryingPowerWatts;
    [ObservableProperty] private bool isFeedEnabled;
    [ObservableProperty] private bool isDryingEnabled;
    [ObservableProperty] private decimal dryingHours;

    [NotMapped]
    public bool SupportsDrying => UnitType.SupportsDrying();
}

public partial class FilamentUsage : ObservableObject
{
    public int Id { get; set; }
    public int QuoteItemId { get; set; }

    [ObservableProperty] private int? filamentId;
    [ObservableProperty] private string filamentName = "";
    [ObservableProperty] private string materialType = "";
    [ObservableProperty] private string colorHex = "#FFFFFF";
    /// <summary>Cena za kilogram w chwili wyceny (PLN/kg).</summary>
    [ObservableProperty] private decimal pricePerKg;
    /// <summary>Zużycie na jeden wydruk (g).</summary>
    [ObservableProperty] private decimal grams;

    public void ApplyFilament(Filament f)
    {
        FilamentId = f.Id;
        FilamentName = f.DisplayName;
        MaterialType = f.MaterialType;
        ColorHex = f.ColorHex;
        PricePerKg = Math.Round(f.PricePerKg, 4);
    }
}
