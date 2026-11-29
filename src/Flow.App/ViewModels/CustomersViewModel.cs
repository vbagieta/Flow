using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Flow.App.Controls;
using Flow.Core.Models;

namespace Flow.App.ViewModels;

public partial class CustomersViewModel : ObservableObject
{
    private readonly AppServices _services;
    private List<Customer> _all = [];

    public IReadOnlyList<string> CustomerFilterOptions { get; } = ["Wszyscy", "Firmy (NIP)", "Osoby prywatne"];
    public ObservableCollection<Customer> Customers { get; } = [];

    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private string selectedTypeFilter = "Wszyscy";
    [ObservableProperty] private Customer? selectedCustomer;
    [ObservableProperty] private Customer? editingCustomer;
    [ObservableProperty] private int selectedCustomerQuotesCount;

    public CustomersViewModel(AppServices services)
    {
        _services = services;
    }

    partial void OnSelectedTypeFilterChanged(string value) => ApplyFilter();

    public async Task LoadAsync()
    {
        var selectedId = SelectedCustomer?.Id;
        _all = await _services.Data.GetCustomersAsync();
        ApplyFilter();
        if (selectedId != null)
            SelectedCustomer = Customers.FirstOrDefault(c => c.Id == selectedId);
        SelectedCustomer ??= Customers.FirstOrDefault();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    partial void OnSelectedCustomerChanged(Customer? value)
    {
        EditingCustomer = value == null ? null : Clone(value);
        _ = RefreshQuoteCountAsync(value?.Id);
    }

    private async Task RefreshQuoteCountAsync(int? customerId)
    {
        SelectedCustomerQuotesCount = customerId is > 0
            ? await _services.Data.CountQuotesForCustomerAsync(customerId.Value)
            : 0;
    }

    private void ApplyFilter()
    {
        var q = SearchText.Trim();
        var filtered = _all.Where(c =>
            (SelectedTypeFilter == "Wszyscy" ||
             (SelectedTypeFilter == "Firmy (NIP)" && (c.IsCompany || !string.IsNullOrWhiteSpace(c.Nip))) ||
             (SelectedTypeFilter == "Osoby prywatne" && !c.IsCompany && string.IsNullOrWhiteSpace(c.Nip))) &&
            (string.IsNullOrEmpty(q) ||
             c.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
             c.Nip.Contains(q, StringComparison.OrdinalIgnoreCase) ||
             c.Email.Contains(q, StringComparison.OrdinalIgnoreCase) ||
             c.Phone.Contains(q, StringComparison.OrdinalIgnoreCase) ||
             c.City.Contains(q, StringComparison.OrdinalIgnoreCase)));

        Customers.Clear();
        foreach (var c in filtered) Customers.Add(c);
    }

    [RelayCommand]
    private void AddNew()
    {
        SelectedCustomer = null;
        SelectedCustomerQuotesCount = 0;
        EditingCustomer = new Customer { IsCompany = true };
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (EditingCustomer == null) return;
        if (string.IsNullOrWhiteSpace(EditingCustomer.Name))
        {
            _services.Notify("Podaj nazwę firmy lub imię i nazwisko klienta.", isError: true);
            return;
        }
        await _services.Data.SaveCustomerAsync(EditingCustomer);
        var savedId = EditingCustomer.Id;
        await LoadAsync();
        SelectedCustomer = Customers.FirstOrDefault(c => c.Id == savedId);
        _services.RaiseCatalogChanged();
        _services.Notify("Zapisano klienta.");
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (EditingCustomer == null || EditingCustomer.Id == 0)
        {
            EditingCustomer = SelectedCustomer == null ? null : Clone(SelectedCustomer);
            return;
        }
        var confirmed = FlowConfirmDialog.Confirm(
            "Usuwanie klienta",
            $"Czy na pewno usunąć klienta „{EditingCustomer.DisplayName}”? Tej operacji nie można cofnąć.");
        if (!confirmed) return;

        try
        {
            await _services.Data.DeleteCustomerAsync(EditingCustomer.Id);
            SelectedCustomer = null;
            EditingCustomer = null;
            await LoadAsync();
            _services.RaiseCatalogChanged();
            _services.Notify("Usunięto klienta.");
        }
        catch (Exception ex)
        {
            _services.Notify(ex.Message, isError: true);
        }
    }

    private static Customer Clone(Customer c) => new()
    {
        Id = c.Id,
        Name = c.Name,
        IsCompany = c.IsCompany,
        ContactPerson = c.ContactPerson,
        Nip = c.Nip,
        Street = c.Street,
        PostalCode = c.PostalCode,
        City = c.City,
        Email = c.Email,
        Phone = c.Phone,
        Notes = c.Notes,
        CreatedAt = c.CreatedAt
    };
}
