using Flow.Core.Models;
using Flow.Core.Pricing;
using Xunit;

namespace Flow.Tests;

public class PricingEngineTests
{
    [Fact]
    public void CalculatesFullCostModelWithMultiFilamentAndOrderAdjustments()
    {
        var printer = new Printer
        {
            Id = 1,
            Manufacturer = "Bambu Lab",
            Model = "P1S",
            PurchasePrice = 3000m,
            ResidualValue = 0m,
            LifetimeHours = 3000m, // 1.00 zł/h
            MaintenanceCostPerHour = 0.50m,
            IsEnclosed = true,
            HasHeatedChamber = false,
            DefaultPowerWatts = 120m,
            PowerProfiles =
            [
                new PrinterPowerProfile { MaterialType = "PLA", AveragePowerWatts = 100m },
                new PrinterPowerProfile { MaterialType = "ABS", AveragePowerWatts = 200m },
            ]
        };

        var quote = new Quote
        {
            ElectricityPricePerKwh = 1.00m,
            LaborRatePerHour = 60m,
            FailureRatePercent = 10m,
            MarginPercent = 25m,
            DiscountPercent = 5m,
            PackagingCost = 5m,
            ShippingCost = 15m,
            MinimumOrderValue = 0m,
            VatRate = 23m
        };

        var item = new QuoteItem
        {
            Name = "Obudowa",
            Quantity = 5,
            PiecesPerPrint = 2,      // 3 wydruki
            PrintTimeMinutes = 120m, // 2h * 3 = 6h
            PrepMinutes = 15m,
            PostProcessMinutesPerPiece = 3m, // 15 + 15 = 30 min = 0.5h → 30 zł
            ExtraCostPerPiece = 2m,          // 10 zł
            QuantityDiscountPercent = 10m,
            FilamentUsages =
            [
                new FilamentUsage { FilamentId = 1, FilamentName = "PLA Czarny", MaterialType = "PLA", PricePerKg = 100m, Grams = 50m },
                new FilamentUsage { FilamentId = 2, FilamentName = "ABS Biały", MaterialType = "ABS", PricePerKg = 120m, Grams = 25m }
            ]
        };
        PricingEngine.ApplyPrinter(item, printer);
        quote.Items.Add(item);

        var calc = PricingEngine.Calculate(quote);
        var ic = Assert.Single(calc.Items);

        Assert.Equal(3, ic.Prints);
        Assert.Equal(6m, ic.TotalPrintHours);
        Assert.Equal(200m, ic.PowerWatts); // ABS ma wyższy pobór mocy niż PLA
        // Materiał: (50*3=150g * 100/1000 = 15) + (25*3=75g * 120/1000 = 9) = 24 zł
        Assert.Equal(24m, ic.MaterialCost);
        // Prąd: 0.2 kW * 6h * 1.00 = 1.20 zł
        Assert.Equal(1.20m, ic.EnergyCost);
        // Amortyzacja: 1.00 * 6 = 6.00 zł; Serwis: 0.50 * 6 = 3.00 zł
        Assert.Equal(6m, ic.AmortizationCost);
        Assert.Equal(3m, ic.MaintenanceCost);
        // Nieudane: 10% z (24 + 1.20 + 6 + 3) = 3.42 zł
        Assert.Equal(3.42m, ic.FailureCost);
        // Praca: 30 zł; Dodatki: 10 zł → Suma kosztów = 77.62 zł
        Assert.Equal(30m, ic.LaborCost);
        Assert.Equal(10m, ic.ExtraCost);
        Assert.Equal(77.62m, ic.TotalCost);

        // VAT 23%
        Assert.Equal(PricingEngine.Round2(calc.TotalNet * 0.23m), calc.VatAmount);
        Assert.Equal(calc.TotalNet + calc.VatAmount, calc.TotalGross);
        Assert.Empty(ic.Warnings);
    }

    [Fact]
    public void AppliesMinimumOrderSurchargeAndZeroVat()
    {
        var quote = new Quote
        {
            ElectricityPricePerKwh = 1m,
            LaborRatePerHour = 60m,
            MarginPercent = 20m,
            MinimumOrderValue = 50m,
            VatRate = 0m
        };
        var item = new QuoteItem
        {
            Name = "Drobiazg",
            Quantity = 1,
            PiecesPerPrint = 1,
            PrintTimeMinutes = 30m,
            PrinterName = "A1",
            PrinterPowerWatts = 100m,
            FilamentUsages = [new FilamentUsage { FilamentName = "PLA", MaterialType = "PLA", PricePerKg = 80m, Grams = 10m }]
        };
        quote.Items.Add(item);

        var calc = PricingEngine.Calculate(quote);
        Assert.True(calc.MinimumOrderSurcharge > 0m);
        Assert.Equal(50m, calc.TotalNet);
        Assert.Equal(0m, calc.VatAmount);
        Assert.Equal(50m, calc.TotalGross);
    }

    [Fact]
    public void WarnsWhenPrinterLacksEnclosureOrHeatedChamber()
    {
        var openPrinter = new Printer { Id = 1, Manufacturer = "Bambu Lab", Model = "A1", IsEnclosed = false, HasHeatedChamber = false };
        var quote = new Quote();
        var item = new QuoteItem
        {
            Quantity = 1,
            PrintTimeMinutes = 60m,
            FilamentUsages =
            [
                new FilamentUsage { FilamentId = 1, FilamentName = "ABS", MaterialType = "ABS", Grams = 20m, PricePerKg = 90m },
                new FilamentUsage { FilamentId = 2, FilamentName = "PA-CF", MaterialType = "PA-CF", Grams = 10m, PricePerKg = 250m },
            ]
        };
        PricingEngine.ApplyPrinter(item, openPrinter);
        quote.Items.Add(item);

        var ic = PricingEngine.CalculateItem(item, quote);
        Assert.Contains(ic.Warnings, w => w.Contains("ABS") && w.Contains("zamkniętą obudową"));
        Assert.Contains(ic.Warnings, w => w.Contains("PA-CF") && w.Contains("grzaną komorą"));
    }

    [Fact]
    public void MultiNozzleAndAmsEnergyCalculation()
    {
        var printer = new Printer
        {
            Id = 2,
            Manufacturer = "Bambu Lab",
            Model = "H2D",
            IsEnclosed = true,
            HasHeatedChamber = true,
            DefaultPowerWatts = 200m,
            MultiNozzleEnabled = true,
            MultiNozzlePowerWatts = 75m,
            AmsUnits =
            [
                new PrinterAmsUnit { UnitType = AmsUnitType.Ams2Pro, FeedPowerWatts = 12m, DryingPowerWatts = 80m },
                new PrinterAmsUnit { UnitType = AmsUnitType.AmsHt, FeedPowerWatts = 12m, DryingPowerWatts = 150m },
            ]
        };

        var quote = new Quote { ElectricityPricePerKwh = 1.00m };
        var item = new QuoteItem
        {
            Quantity = 1,
            PiecesPerPrint = 1,
            PrintTimeMinutes = 120m, // 2h
            FilamentUsages = [new FilamentUsage { FilamentId = 1, FilamentName = "ABS", MaterialType = "ABS", Grams = 50m, PricePerKg = 90m }]
        };

        PricingEngine.ApplyPrinter(item, printer);
        item.UseMultiNozzle = true;
        Assert.Equal(2, item.AmsUsages.Count);
        item.AmsUsages[0].IsFeedEnabled = true;
        item.AmsUsages[0].IsDryingEnabled = true;
        item.AmsUsages[0].DryingHours = 3m;
        item.AmsUsages[1].IsFeedEnabled = true;
        item.AmsUsages[1].IsDryingEnabled = false;

        // ((200 + 75 + 12 + 12) * 2 + (80 * 3)) / 1000 = (598 + 240) / 1000 = 0.838 kWh
        var ic = PricingEngine.CalculateItem(item, quote);
        Assert.Equal(299m, ic.PowerWatts);
        Assert.Equal(0.838m, ic.EnergyKwh);
        Assert.Equal(0.838m, ic.EnergyCost);
    }

    [Fact]
    public void BambuLabPresetsMapPowerProfilesAndChamberDeltaRules()
    {
        Assert.Equal(14, Flow.Core.Presets.BambuLabPresets.Printers.Count);
        Assert.Equal(5, Flow.Core.Presets.BambuLabPresets.AmsAddons.Count);

        var h2dPreset = Flow.Core.Presets.BambuLabPresets.Printers.Single(p => p.Id == "bambu_h2d");
        var h2d = Flow.Core.Presets.BambuLabPresets.ToPrinter(h2dPreset);

        Assert.True(h2d.HasHeatedChamber);
        Assert.True(h2d.MultiNozzleEnabled);
        Assert.Equal(197m, h2d.GetPowerWatts("PLA"));
        Assert.Equal(197m, h2d.GetPowerWatts("PLA Silk")); // Fallback po prefiksie
        Assert.Equal(150m, h2d.GetPowerWatts("PETG-HF"));  // Fallback po prefiksie
        Assert.Equal(255m, h2d.GetPowerWatts("ASA-CF"));   // Bazowa moc inżynieryjna bez komory
        Assert.Equal(140m, h2d.ChamberHeatingDeltaWatts);

        var quote = new Quote { ElectricityPricePerKwh = 1.00m };
        var item = new QuoteItem
        {
            Quantity = 1,
            PiecesPerPrint = 1,
            PrintTimeMinutes = 60m,
            FilamentUsages = [new FilamentUsage { FilamentId = 1, FilamentName = "ABS", MaterialType = "ABS", Grams = 30m, PricePerKg = 90m }]
        };
        PricingEngine.ApplyPrinter(item, h2d);
        // Czysta addytywność: dla ABS UseHeatedChamber = true -> 255 + 140 = 395 W
        var icEng = PricingEngine.CalculateItem(item, quote);
        Assert.Equal(395m, icEng.PowerWatts);

        // Gdy wyłączymy grzanie komory dla ABS -> sama moc bazowa 255 W
        item.UseHeatedChamber = false;
        var icEngNoChamber = PricingEngine.CalculateItem(item, quote);
        Assert.Equal(255m, icEngNoChamber.PowerWatts);
    }
}
