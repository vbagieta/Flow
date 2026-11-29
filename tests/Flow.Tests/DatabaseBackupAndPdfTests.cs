using System.Text;
using Flow.Core.Models;
using Flow.Core.Pricing;
using Flow.Infrastructure;
using Flow.Infrastructure.Backup;
using Flow.Infrastructure.Data;
using Flow.Infrastructure.Pdf;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Flow.Tests;

public class DatabaseBackupAndPdfTests : IDisposable
{
    private readonly string _tempDir;

    public DatabaseBackupAndPdfTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"flow_test_{Guid.NewGuid():N}");
        AppPaths.SetDataDir(_tempDir);
        DatabaseInitializer.Initialize();
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }

    [Fact]
    public async Task EndToEndQuoteNumberingBackupRestoreAndPdfGeneration()
    {
        var data = new DataService();
        var filaments = await data.GetFilamentsAsync();
        var printers = await data.GetPrintersAsync();
        var settings = await data.GetSettingsAsync();

        // Domyślnie baza nie zawiera żadnych filamentów ani drukarek
        Assert.Empty(filaments);
        Assert.Empty(printers);

        // Dodajemy testowe filamenty i drukarkę
        var f1 = new Filament { Manufacturer = "Bambu Lab", Series = "PLA Basic", MaterialType = "PLA", ColorName = "Czarny", ColorHex = "#000000", SpoolPrice = 89.99m, SpoolWeightGrams = 1000m, Density = 1.26m };
        var f2 = new Filament { Manufacturer = "Bambu Lab", Series = "PLA Basic", MaterialType = "PLA", ColorName = "Biały", ColorHex = "#FFFFFF", SpoolPrice = 89.99m, SpoolWeightGrams = 1000m, Density = 1.26m };
        await data.SaveFilamentAsync(f1);
        await data.SaveFilamentAsync(f2);

        var printer = new Printer { Manufacturer = "Bambu Lab", Model = "P1S", PurchasePrice = 2999m, LifetimeHours = 6000m, MaintenanceCostPerHour = 0.50m, IsEnclosed = true, DefaultPowerWatts = 120m };
        await data.SavePrinterAsync(printer);

        filaments = await data.GetFilamentsAsync();
        printers = await data.GetPrintersAsync();

        // Klient + wycena
        var customer = new Customer { Name = "Firma Testowa Sp. z o.o.", Nip = "123-456-32-18", City = "Kraków", Email = "biuro@test.pl" };
        await data.SaveCustomerAsync(customer);

        var quote = DataService.NewQuote(settings);
        quote.CreatedAt = new DateTime(2026, 11, 28);
        quote.Title = "Uchwyty montażowe";
        quote.CustomerId = customer.Id;
        quote.Customer = customer;

        var item = new QuoteItem
        {
            Name = "Uchwyt ścienny v2",
            Description = "Wydruk z 30% wypełnieniem",
            Quantity = 10,
            PiecesPerPrint = 2,
            PrintTimeMinutes = 145,
            PrepMinutes = 15,
            PostProcessMinutesPerPiece = 2,
            QuantityDiscountPercent = 5
        };
        var u1 = new FilamentUsage { Grams = 65 };
        u1.ApplyFilament(filaments[0]);
        var u2 = new FilamentUsage { Grams = 12 };
        u2.ApplyFilament(filaments[1]);
        item.FilamentUsages.Add(u1);
        item.FilamentUsages.Add(u2);
        PricingEngine.ApplyPrinter(item, printers[0]);
        quote.Items.Add(item);

        var calc = PricingEngine.Calculate(quote);
        quote.TotalNet = calc.TotalNet;
        quote.TotalGross = calc.TotalGross;
        quote.TotalCost = calc.TotalCost;

        await data.SaveQuoteAsync(quote);
        Assert.Equal("2026/11/001", quote.Number);

        // Kolejna wycena w tym samym miesiącu → 2026/11/002
        var quote2 = DataService.NewQuote(settings);
        quote2.CreatedAt = new DateTime(2026, 11, 29);
        quote2.Title = "Druga wycena";
        await data.SaveQuoteAsync(quote2);
        Assert.Equal("2026/11/002", quote2.Number);

        // Zapis pliku modelu i kopia zapasowa
        File.WriteAllText(Path.Combine(AppPaths.FilesDir, "sample.gcode"), "; test");
        var backupSvc = new BackupService();
        var backupFile = Path.Combine(_tempDir, "test.flowbackup");
        await backupSvc.CreateBackupAsync(backupFile);

        var manifest = backupSvc.ValidateBackup(backupFile);
        Assert.Equal(1, manifest.AttachedFilesCount);

        // Usuwamy drugą wycenę i plik, po czym przywracamy kopię
        await data.DeleteQuoteAsync(quote2.Id);
        File.Delete(Path.Combine(AppPaths.FilesDir, "sample.gcode"));
        Assert.Single(await data.GetQuotesAsync());

        await backupSvc.RestoreBackupAsync(backupFile);
        Assert.Equal(2, (await data.GetQuotesAsync()).Count);
        Assert.True(File.Exists(Path.Combine(AppPaths.FilesDir, "sample.gcode")));

        // Generowanie obu PDF-ów
        var pdf = new PdfService();
        var clientPdf = Path.Combine(_tempDir, "klient.pdf");
        var internalPdf = Path.Combine(_tempDir, "wewnetrzny.pdf");
        pdf.GenerateClientPdf(quote, calc, settings, clientPdf);
        pdf.GenerateInternalPdf(quote, calc, settings, internalPdf);

        Assert.True(new FileInfo(clientPdf).Length > 2000);
        Assert.True(new FileInfo(internalPdf).Length > 2000);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(File.ReadAllBytes(clientPdf)[..5]));
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(File.ReadAllBytes(internalPdf)[..5]));

        // Przypadek warunkowy: brak logo, brak danych firmy, brak klienta, brak nr konta, VAT 0%
        var emptyCompany = new CompanySettings
        {
            CompanyName = "",
            BankAccount = "",
            ClientPdfTerms = "",
            ClientPdfFooter = ""
        };
        quote2.Customer = null;
        quote2.CustomerId = null;
        quote2.VatRate = 0m;
        quote2.Items.Add(new QuoteItem { Name = "Wydruk bez klienta", Quantity = 1, PiecesPerPrint = 1, PrintTimeMinutes = 60 });
        var calc2 = PricingEngine.Calculate(quote2);

        var minimalClientPdf = Path.Combine(_tempDir, "klient_minimal.pdf");
        var minimalInternalPdf = Path.Combine(_tempDir, "wewnetrzny_minimal.pdf");
        pdf.GenerateClientPdf(quote2, calc2, emptyCompany, minimalClientPdf);
        pdf.GenerateInternalPdf(quote2, calc2, emptyCompany, minimalInternalPdf);

        Assert.True(new FileInfo(minimalClientPdf).Length > 1500);
        Assert.True(new FileInfo(minimalInternalPdf).Length > 1500);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(File.ReadAllBytes(minimalClientPdf)[..5]));
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(File.ReadAllBytes(minimalInternalPdf)[..5]));
    }
}
