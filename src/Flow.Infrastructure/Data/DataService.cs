using Flow.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Flow.Infrastructure.Data;

/// <summary>Operacje na bazie danych. Każda metoda używa krótko żyjącego kontekstu.</summary>
public sealed class DataService
{
    private static FlowDbContext Ctx() => FlowDbContext.Create();

    // ------------------------------------------------------------ Filamenty
    public async Task<List<Filament>> GetFilamentsAsync()
    {
        await using var ctx = Ctx();
        var list = await ctx.Filaments.AsNoTracking().ToListAsync();
        return list.OrderBy(f => f.Manufacturer).ThenBy(f => f.MaterialType).ThenBy(f => f.Series).ThenBy(f => f.ColorName).ToList();
    }

    public async Task SaveFilamentAsync(Filament f)
    {
        await using var ctx = Ctx();
        if (f.Id == 0) ctx.Filaments.Add(f); else ctx.Filaments.Update(f);
        await ctx.SaveChangesAsync();
    }

    public async Task DeleteFilamentAsync(int id)
    {
        await using var ctx = Ctx();
        await ctx.FilamentUsages.Where(u => u.FilamentId == id).ExecuteUpdateAsync(s => s.SetProperty(u => u.FilamentId, (int?)null));
        await ctx.Filaments.Where(f => f.Id == id).ExecuteDeleteAsync();
    }

    // ------------------------------------------------------------ Drukarki
    public async Task<List<Printer>> GetPrintersAsync()
    {
        await using var ctx = Ctx();
        var list = await ctx.Printers.AsNoTracking()
            .Include(p => p.PowerProfiles)
            .Include(p => p.AmsUnits)
            .AsSplitQuery()
            .ToListAsync();
        return list.OrderBy(p => p.Manufacturer).ThenBy(p => p.Model).ToList();
    }

    public async Task SavePrinterAsync(Printer p)
    {
        await using var ctx = Ctx();
        await using var tx = await ctx.Database.BeginTransactionAsync();
        if (p.Id != 0)
        {
            var keepProfiles = p.PowerProfiles.Where(x => x.Id != 0).Select(x => x.Id).ToList();
            await ctx.PrinterPowerProfiles.Where(x => x.PrinterId == p.Id && !keepProfiles.Contains(x.Id)).ExecuteDeleteAsync();
            var keepAms = p.AmsUnits.Where(x => x.Id != 0).Select(x => x.Id).ToList();
            await ctx.PrinterAmsUnits.Where(x => x.PrinterId == p.Id && !keepAms.Contains(x.Id)).ExecuteDeleteAsync();
            ctx.Printers.Update(p);
        }
        else ctx.Printers.Add(p);
        await ctx.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task DeletePrinterAsync(int id)
    {
        await using var ctx = Ctx();
        await ctx.QuoteItems.Where(i => i.PrinterId == id).ExecuteUpdateAsync(s => s.SetProperty(i => i.PrinterId, (int?)null));
        await ctx.Printers.Where(p => p.Id == id).ExecuteDeleteAsync();
    }

    // ------------------------------------------------------------ Klienci
    public async Task<List<Customer>> GetCustomersAsync()
    {
        await using var ctx = Ctx();
        var list = await ctx.Customers.AsNoTracking().ToListAsync();
        return list.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public async Task SaveCustomerAsync(Customer c)
    {
        await using var ctx = Ctx();
        if (c.Id == 0) ctx.Customers.Add(c); else ctx.Customers.Update(c);
        await ctx.SaveChangesAsync();
    }

    public async Task<int> CountQuotesForCustomerAsync(int customerId)
    {
        await using var ctx = Ctx();
        return await ctx.Quotes.CountAsync(q => q.CustomerId == customerId);
    }

    public async Task DeleteCustomerAsync(int id)
    {
        await using var ctx = Ctx();
        if (await ctx.Quotes.AnyAsync(q => q.CustomerId == id))
            throw new InvalidOperationException("Nie można usunąć klienta, który ma wyceny.");
        await ctx.Customers.Where(c => c.Id == id).ExecuteDeleteAsync();
    }

    // ------------------------------------------------------------ Ustawienia
    public async Task<CompanySettings> GetSettingsAsync()
    {
        await using var ctx = Ctx();
        var s = await ctx.CompanySettings.AsNoTracking().Include(x => x.QuantityDiscountTiers).FirstOrDefaultAsync();
        if (s == null) return new CompanySettings();
        s.QuantityDiscountTiers = new(s.QuantityDiscountTiers.OrderBy(t => t.MinQuantity));
        return s;
    }

    public async Task SaveSettingsAsync(CompanySettings s)
    {
        await using var ctx = Ctx();
        await using var tx = await ctx.Database.BeginTransactionAsync();
        var keep = s.QuantityDiscountTiers.Where(x => x.Id != 0).Select(x => x.Id).ToList();
        await ctx.QuantityDiscountTiers.Where(x => !keep.Contains(x.Id)).ExecuteDeleteAsync();
        foreach (var t in s.QuantityDiscountTiers) t.CompanySettingsId = s.Id;
        if (await ctx.CompanySettings.AnyAsync(x => x.Id == s.Id)) ctx.CompanySettings.Update(s);
        else ctx.CompanySettings.Add(s);
        await ctx.SaveChangesAsync();
        await tx.CommitAsync();
    }

    // ------------------------------------------------------------ Wyceny
    public async Task<List<Quote>> GetQuotesAsync()
    {
        await using var ctx = Ctx();
        return await ctx.Quotes.AsNoTracking()
            .Include(q => q.Customer)
            .OrderByDescending(q => q.Year).ThenByDescending(q => q.Month).ThenByDescending(q => q.Sequence)
            .ToListAsync();
    }

    public async Task<Quote?> GetQuoteAsync(int id)
    {
        await using var ctx = Ctx();
        var q = await ctx.Quotes.AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Items).ThenInclude(i => i.FilamentUsages)
            .Include(x => x.Items).ThenInclude(i => i.AmsUsages)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id);
        if (q == null) return null;
        q.Items = new(q.Items.OrderBy(i => i.SortOrder).ThenBy(i => i.Id));
        foreach (var item in q.Items)
        {
            item.FilamentUsages = new(item.FilamentUsages.OrderBy(u => u.Id));
            item.AmsUsages = new(item.AmsUsages.OrderBy(a => a.SortOrder).ThenBy(a => a.Id));
        }
        return q;
    }

    /// <summary>Tworzy nową wycenę z domyślnymi parametrami (bez zapisu).</summary>
    public static Quote NewQuote(CompanySettings s) => new()
    {
        CreatedAt = DateTime.Now,
        ValidUntil = DateTime.Today.AddDays(Math.Max(1, s.QuoteValidityDays)),
        VatRate = s.DefaultVatRate,
        ElectricityPricePerKwh = s.ElectricityPricePerKwh,
        LaborRatePerHour = s.LaborRatePerHour,
        MarginPercent = s.DefaultMarginPercent,
        FailureRatePercent = s.FailureRatePercent,
        PackagingCost = s.DefaultPackagingCost,
        ShippingCost = s.DefaultShippingCost,
        MinimumOrderValue = s.MinimumOrderValue,
        Notes = "",
    };

    /// <summary>Podgląd numeru, który dostanie nowa wycena.</summary>
    public async Task<string> PeekNextNumberAsync(DateTime date)
    {
        await using var ctx = Ctx();
        int max = await ctx.Quotes.Where(q => q.Year == date.Year && q.Month == date.Month).MaxAsync(q => (int?)q.Sequence) ?? 0;
        return Quote.FormatNumber(date.Year, date.Month, max + 1);
    }

    public async Task SaveQuoteAsync(Quote quote)
    {
        await using var ctx = Ctx();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        if (quote.Sequence == 0)
        {
            int y = quote.CreatedAt.Year, m = quote.CreatedAt.Month;
            int max = await ctx.Quotes.Where(q => q.Year == y && q.Month == m).MaxAsync(q => (int?)q.Sequence) ?? 0;
            quote.Year = y;
            quote.Month = m;
            quote.Sequence = max + 1;
        }

        for (int i = 0; i < quote.Items.Count; i++) quote.Items[i].SortOrder = i;
        quote.UpdatedAt = DateTime.Now;

        if (quote.Id != 0)
        {
            var keepItems = quote.Items.Where(i => i.Id != 0).Select(i => i.Id).ToList();
            await ctx.QuoteItems.Where(i => i.QuoteId == quote.Id && !keepItems.Contains(i.Id)).ExecuteDeleteAsync();

            var keepUsages = quote.Items.SelectMany(i => i.FilamentUsages).Where(u => u.Id != 0).Select(u => u.Id).ToList();
            await ctx.FilamentUsages.Where(u => keepItems.Contains(u.QuoteItemId) && !keepUsages.Contains(u.Id)).ExecuteDeleteAsync();

            var keepAms = quote.Items.SelectMany(i => i.AmsUsages).Where(a => a.Id != 0).Select(a => a.Id).ToList();
            await ctx.QuoteItemAmsUsages.Where(a => keepItems.Contains(a.QuoteItemId) && !keepAms.Contains(a.Id)).ExecuteDeleteAsync();

            ctx.Quotes.Update(quote);
        }
        else
        {
            ctx.Quotes.Add(quote);
        }

        if (quote.Customer != null)
            ctx.Entry(quote.Customer).State = quote.Customer.Id == 0 ? EntityState.Added : EntityState.Unchanged;

        await ctx.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task UpdateQuoteStatusAsync(int id, QuoteStatus status)
    {
        await using var ctx = Ctx();
        await ctx.Quotes.Where(q => q.Id == id).ExecuteUpdateAsync(s => s.SetProperty(q => q.Status, status));
    }

    public async Task DeleteQuoteAsync(int id)
    {
        await using var ctx = Ctx();
        await ctx.Quotes.Where(q => q.Id == id).ExecuteDeleteAsync();
    }

    public async Task DeleteAllQuotesAsync()
    {
        await using var ctx = Ctx();
        await using var tx = await ctx.Database.BeginTransactionAsync();
        await ctx.QuoteItemAmsUsages.ExecuteDeleteAsync();
        await ctx.FilamentUsages.ExecuteDeleteAsync();
        await ctx.QuoteItems.ExecuteDeleteAsync();
        await ctx.Quotes.ExecuteDeleteAsync();
        await tx.CommitAsync();
    }

    public async Task<bool> IsQuoteNumberTakenAsync(int year, int month, int sequence, int excludeQuoteId = 0)
    {
        await using var ctx = Ctx();
        return await ctx.Quotes.AnyAsync(q =>
            q.Year == year && q.Month == month && q.Sequence == sequence && q.Id != excludeQuoteId);
    }

    /// <summary>Tworzy kopię wyceny jako nowy szkic (bez zapisu).</summary>
    public async Task<Quote?> DuplicateQuoteAsync(int id, CompanySettings settings)
    {
        var q = await GetQuoteAsync(id);
        if (q == null) return null;
        q.Id = 0;
        q.Sequence = 0;
        q.Year = 0;
        q.Month = 0;
        q.CreatedAt = DateTime.Now;
        q.ValidUntil = DateTime.Today.AddDays(Math.Max(1, settings.QuoteValidityDays));
        q.Status = QuoteStatus.Draft;
        foreach (var item in q.Items)
        {
            item.Id = 0;
            item.QuoteId = 0;
            foreach (var u in item.FilamentUsages) { u.Id = 0; u.QuoteItemId = 0; }
            foreach (var a in item.AmsUsages) { a.Id = 0; a.QuoteItemId = 0; }
        }
        return q;
    }
}
