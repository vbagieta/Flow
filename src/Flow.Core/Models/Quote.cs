using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations.Schema;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Flow.Core.Models;

public enum QuoteStatus
{
    Draft = 0,
    Sent = 1,
    Accepted = 2,
    Rejected = 3,
    Completed = 4
}

public static class QuoteStatusExtensions
{
    public static string ToPolish(this QuoteStatus status) => status switch
    {
        QuoteStatus.Draft => "Szkic",
        QuoteStatus.Sent => "Wysłana",
        QuoteStatus.Accepted => "Zaakceptowana",
        QuoteStatus.Rejected => "Odrzucona",
        QuoteStatus.Completed => "Zrealizowana",
        _ => status.ToString()
    };

    public static IReadOnlyList<QuoteStatus> All { get; } = Enum.GetValues<QuoteStatus>();
}

public partial class Quote : ObservableObject
{
    public int Id { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Number))]
    private int year;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Number))]
    private int month;

    /// <summary>Numer zlecenia w danym miesiącu (0 = jeszcze nie nadany).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Number))]
    private int sequence;

    [ObservableProperty] private DateTime createdAt = DateTime.Now;
    [ObservableProperty] private DateTime validUntil = DateTime.Today.AddDays(14);
    [ObservableProperty] private string title = "";
    [ObservableProperty] private QuoteStatus status = QuoteStatus.Draft;

    [ObservableProperty] private int? customerId;
    [ObservableProperty] private Customer? customer;

    /// <summary>Stawka VAT w % (0 lub 23).</summary>
    [ObservableProperty] private decimal vatRate = 23m;

    // ---- Parametry wyceny (kopiowane z ustawień przy tworzeniu) ----
    [ObservableProperty] private decimal electricityPricePerKwh;
    [ObservableProperty] private decimal laborRatePerHour;
    [ObservableProperty] private decimal marginPercent;
    [ObservableProperty] private decimal failureRatePercent;
    /// <summary>Dodatkowy rabat na całe zlecenie (%).</summary>
    [ObservableProperty] private decimal discountPercent;
    /// <summary>Kwotowy rabat na całe zlecenie (PLN netto).</summary>
    [ObservableProperty] private decimal discountAmount;
    /// <summary>Czy użyć rabatu kwotowego zamiast procentowego na całe zlecenie.</summary>
    [ObservableProperty] private bool useOrderDiscountAmount;
    [ObservableProperty] private decimal packagingCost;
    [ObservableProperty] private decimal shippingCost;
    [ObservableProperty] private decimal minimumOrderValue;

    [ObservableProperty] private string notes = "";
    [ObservableProperty] private string internalNotes = "";

    // ---- Zapamiętane sumy (do listy wycen) ----
    [ObservableProperty] private decimal totalNet;
    [ObservableProperty] private decimal totalGross;
    [ObservableProperty] private decimal totalCost;

    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public ObservableCollection<QuoteItem> Items { get; set; } = [];

    /// <summary>Numer w formacie ROK/MIESIĄC/NUMER, np. 2026/11/007.</summary>
    public string Number => Sequence > 0 ? FormatNumber(Year, Month, Sequence) : "(nowa)";

    public static string FormatNumber(int year, int month, int sequence) => $"{year}/{month:00}/{sequence:000}";

    /// <summary>Nazwa bezpieczna dla plików, np. 2026-11-007.</summary>
    [NotMapped]
    public string FileSafeNumber => Sequence > 0 ? $"{Year}-{Month:00}-{Sequence:000}" : "nowa";
}
