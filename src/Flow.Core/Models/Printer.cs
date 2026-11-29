using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations.Schema;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Flow.Core.Models;

public enum AmsUnitType
{
    Ams = 0,
    Ams2Pro = 1,
    AmsHt = 2,
    AmsLite = 3,
    Ams3P = 4
}

public static class AmsUnitTypeExtensions
{
    public static string ToDisplayName(this AmsUnitType type) => type switch
    {
        AmsUnitType.Ams => "AMS (Gen 1)",
        AmsUnitType.AmsLite => "AMS lite",
        AmsUnitType.Ams2Pro => "AMS 2 Pro",
        AmsUnitType.Ams3P => "AMS 3P",
        AmsUnitType.AmsHt => "AMS HT",
        _ => type.ToString()
    };

    public static decimal DefaultFeedWatts(this AmsUnitType type) => type switch
    {
        AmsUnitType.AmsLite => 3.7m,
        AmsUnitType.Ams => 5.8m,
        AmsUnitType.Ams2Pro => 12.0m,
        AmsUnitType.Ams3P => 12.0m,
        AmsUnitType.AmsHt => 12.0m,
        _ => 12.0m
    };

    public static decimal DefaultDryingWatts(this AmsUnitType type) => type switch
    {
        AmsUnitType.Ams2Pro => 80.0m,
        AmsUnitType.Ams3P => 52.0m,
        AmsUnitType.AmsHt => 170.0m,
        _ => 0m
    };

    public static bool SupportsDrying(this AmsUnitType type) =>
        type is AmsUnitType.Ams2Pro or AmsUnitType.Ams3P or AmsUnitType.AmsHt;

    public static IReadOnlyList<AmsUnitType> All { get; } =
    [
        AmsUnitType.AmsLite,
        AmsUnitType.Ams,
        AmsUnitType.Ams2Pro,
        AmsUnitType.Ams3P,
        AmsUnitType.AmsHt
    ];
}

public partial class Printer : ObservableObject
{
    public int Id { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    private string manufacturer = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    private string model = "";

    /// <summary>Cena zakupu (PLN).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AmortizationPerHour))]
    private decimal purchasePrice;

    /// <summary>Szacowana wartość odsprzedaży po okresie eksploatacji (PLN).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AmortizationPerHour))]
    private decimal residualValue;

    /// <summary>Przewidywana żywotność w godzinach druku.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AmortizationPerHour))]
    private decimal lifetimeHours = 5000m;

    /// <summary>Koszt serwisu i części eksploatacyjnych na godzinę druku (PLN/h).</summary>
    [ObservableProperty]
    private decimal maintenanceCostPerHour = 0.50m;

    [ObservableProperty]
    private bool isEnclosed;

    [ObservableProperty]
    private bool hasHeatedChamber;

    [ObservableProperty]
    private int maxChamberTemperature;

    [ObservableProperty]
    private int buildVolumeX = 256;

    [ObservableProperty]
    private int buildVolumeY = 256;

    [ObservableProperty]
    private int buildVolumeZ = 256;

    [ObservableProperty]
    private int maxNozzleTemperature = 300;

    /// <summary>Liczba głowic / szpul obsługiwanych jednocześnie (np. AMS = 4).</summary>
    [ObservableProperty]
    private int maxFilaments = 1;

    /// <summary>Średni pobór mocy, gdy dla materiału nie ma osobnego profilu (W).</summary>
    [ObservableProperty]
    private decimal defaultPowerWatts = 120m;

    /// <summary>Czy drukarka obsługuje konfigurację wielodyszową (Multi-Nozzle).</summary>
    [ObservableProperty]
    private bool multiNozzleEnabled;

    /// <summary>Dodatkowy pobór mocy w trybie Multi-Nozzle (W).</summary>
    [ObservableProperty]
    private decimal multiNozzlePowerWatts = 75m;

    /// <summary>Szacowany narzut mocy na utrzymanie grzanej komory (W).</summary>
    [ObservableProperty]
    private decimal chamberHeatingDeltaWatts;

    [ObservableProperty]
    private decimal idlePowerWatts;

    [ObservableProperty]
    private decimal peakPowerWatts;

    [ObservableProperty]
    private decimal avgPurgePerSwapGrams;

    [ObservableProperty]
    private string notes = "";

    public ObservableCollection<PrinterPowerProfile> PowerProfiles { get; set; } = [];

    public ObservableCollection<PrinterAmsUnit> AmsUnits { get; set; } = [];

    public decimal AmortizationPerHour =>
        LifetimeHours > 0 ? Math.Max(0m, PurchasePrice - ResidualValue) / LifetimeHours : 0m;

    public string DisplayName => string.Join(' ', new[] { Manufacturer, Model }.Where(s => !string.IsNullOrWhiteSpace(s)));

    private static readonly string[][] MaterialFallbackGroups =
    [
        ["PLA", "PLA+", "PLA-CF", "TPU"],
        ["PETG", "PETG-CF", "BVOH", "PVA"],
        ["ABS", "ASA", "PC", "PA", "PAHT-CF", "PET-CF", "PPA-CF", "PPS-CF"]
    ];

    private static readonly string[] MaterialPrefixes =
        ["PAHT", "PETG", "PLA", "ASA", "ABS", "TPU", "PVA", "BVOH", "PPA", "PPS", "PET", "PA", "PC"];

    /// <summary>Średni pobór mocy dla danego typu materiału (z dopasowaniem prefiksu i grupy bazowej).</summary>
    public decimal GetPowerWatts(string? materialType)
    {
        if (string.IsNullOrWhiteSpace(materialType))
            return DefaultPowerWatts;

        var norm = materialType.Trim();

        // 1. Dokładne dopasowanie (case-insensitive)
        var exact = PowerProfiles.FirstOrDefault(p =>
            string.Equals(p.MaterialType, norm, StringComparison.OrdinalIgnoreCase));
        if (exact != null) return exact.AveragePowerWatts;

        // 2. Dopasowanie po prefiksie (np. "PLA Silk" -> "PLA", "PETG-HF" -> "PETG", "ASA-CF" -> "ASA")
        var matchedPrefix = MaterialPrefixes.FirstOrDefault(pref =>
            norm.StartsWith(pref, StringComparison.OrdinalIgnoreCase));
        if (matchedPrefix != null)
        {
            var prefixProfile = PowerProfiles.FirstOrDefault(p =>
                string.Equals(p.MaterialType, matchedPrefix, StringComparison.OrdinalIgnoreCase));
            if (prefixProfile != null) return prefixProfile.AveragePowerWatts;

            var sameGroup = MaterialFallbackGroups.FirstOrDefault(g =>
                g.Any(m => string.Equals(m, matchedPrefix, StringComparison.OrdinalIgnoreCase)));
            if (sameGroup != null)
            {
                var groupProfile = PowerProfiles.FirstOrDefault(p =>
                    sameGroup.Any(m => string.Equals(m, p.MaterialType, StringComparison.OrdinalIgnoreCase)));
                if (groupProfile != null) return groupProfile.AveragePowerWatts;
            }
        }

        // 3. Dopasowanie po grupie bazowej dla pełnej nazwy
        var directGroup = MaterialFallbackGroups.FirstOrDefault(g =>
            g.Any(m => string.Equals(m, norm, StringComparison.OrdinalIgnoreCase)));
        if (directGroup != null)
        {
            var groupProfile = PowerProfiles.FirstOrDefault(p =>
                directGroup.Any(m => string.Equals(m, p.MaterialType, StringComparison.OrdinalIgnoreCase)));
            if (groupProfile != null) return groupProfile.AveragePowerWatts;
        }

        return DefaultPowerWatts;
    }

    public override string ToString() => DisplayName;
}

public partial class PrinterPowerProfile : ObservableObject
{
    public int Id { get; set; }
    public int PrinterId { get; set; }

    [ObservableProperty]
    private string materialType = "PLA";

    [ObservableProperty]
    private decimal averagePowerWatts = 120m;
}

public partial class PrinterAmsUnit : ObservableObject
{
    public int Id { get; set; }
    public int PrinterId { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SupportsDrying))]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    private AmsUnitType unitType = AmsUnitType.Ams;

    [ObservableProperty]
    private decimal feedPowerWatts = 12m;

    [ObservableProperty]
    private decimal dryingPowerWatts;

    [NotMapped]
    public bool SupportsDrying => UnitType.SupportsDrying();

    [NotMapped]
    public string DisplayName => UnitType.ToDisplayName();

    partial void OnUnitTypeChanged(AmsUnitType value)
    {
        FeedPowerWatts = value.DefaultFeedWatts();
        DryingPowerWatts = value.DefaultDryingWatts();
    }
}
