using CommunityToolkit.Mvvm.ComponentModel;

namespace Flow.Core.Models;

public partial class Customer : ObservableObject
{
    public int Id { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    private string name = "";

    [ObservableProperty]
    private bool isCompany;

    [ObservableProperty]
    private string contactPerson = "";

    [ObservableProperty]
    private string nip = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AddressLine))]
    private string street = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AddressLine))]
    private string postalCode = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AddressLine))]
    private string city = "";

    [ObservableProperty]
    private string email = "";

    [ObservableProperty]
    private string phone = "";

    [ObservableProperty]
    private string notes = "";

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? "(bez nazwy)" : Name;

    public string AddressLine
    {
        get
        {
            var cityLine = string.Join(' ', new[] { PostalCode, City }.Where(s => !string.IsNullOrWhiteSpace(s)));
            return string.Join(", ", new[] { Street, cityLine }.Where(s => !string.IsNullOrWhiteSpace(s)));
        }
    }

    public override string ToString() => DisplayName;
}
