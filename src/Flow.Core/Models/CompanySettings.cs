using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Flow.Core.Models;

/// <summary>Dane firmy oraz domyślne parametry wyceny (jeden rekord).</summary>
public partial class CompanySettings : ObservableObject
{
    public int Id { get; set; } = 1;

    // ---- Dane firmy ----
    [ObservableProperty] private string companyName = "";
    [ObservableProperty] private string street = "";
    [ObservableProperty] private string postalCode = "";
    [ObservableProperty] private string city = "";
    [ObservableProperty] private string nip = "";
    [ObservableProperty] private string phone = "";
    [ObservableProperty] private string email = "";
    [ObservableProperty] private string website = "";
    [ObservableProperty] private string bankName = "";
    [ObservableProperty] private string bankAccount = "";
    [ObservableProperty] private byte[]? logo;

    // ---- Domyślne parametry wyceny ----
    /// <summary>Cena energii elektrycznej (PLN/kWh).</summary>
    [ObservableProperty] private decimal electricityPricePerKwh = 1.10m;
    /// <summary>Stawka za pracę – przygotowanie, slicing, obróbka (PLN/h).</summary>
    [ObservableProperty] private decimal laborRatePerHour = 60m;
    [ObservableProperty] private decimal defaultMarginPercent = 30m;
    /// <summary>Narzut na nieudane wydruki (% kosztu produkcji).</summary>
    [ObservableProperty] private decimal failureRatePercent = 10m;
    [ObservableProperty] private decimal defaultVatRate = 23m;
    [ObservableProperty] private int quoteValidityDays = 14;
    [ObservableProperty] private decimal defaultPackagingCost;
    [ObservableProperty] private decimal defaultShippingCost;
    [ObservableProperty] private decimal minimumOrderValue;
    [ObservableProperty] private decimal defaultPrepMinutes = 15m;
    [ObservableProperty] private decimal defaultPostProcessMinutesPerPiece = 2m;
    [ObservableProperty] private bool applyQuantityDiscountsByDefault = true;

    // ---- PDF ----
    [ObservableProperty] private string clientPdfFooter = "Dziękujemy za zainteresowanie naszą ofertą.";
    [ObservableProperty] private string clientPdfTerms = "Termin realizacji ustalany indywidualnie po akceptacji wyceny.";

    // ---- Kopie zapasowe ----
    [ObservableProperty] private bool automaticBackups = true;
    [ObservableProperty] private int automaticBackupsToKeep = 10;

    public ObservableCollection<QuantityDiscountTier> QuantityDiscountTiers { get; set; } = [];

    public decimal GetQuantityDiscount(int quantity) =>
        QuantityDiscountTiers.Where(t => t.MinQuantity <= quantity)
                             .OrderByDescending(t => t.MinQuantity)
                             .Select(t => t.DiscountPercent)
                             .FirstOrDefault();
}

/// <summary>Próg rabatu ilościowego: od X sztuk w pozycji rabat Y%.</summary>
public partial class QuantityDiscountTier : ObservableObject
{
    public int Id { get; set; }
    public int CompanySettingsId { get; set; } = 1;

    [ObservableProperty] private int minQuantity = 10;
    [ObservableProperty] private decimal discountPercent = 5m;
}
