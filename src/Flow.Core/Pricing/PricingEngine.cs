using Flow.Core.Materials;
using Flow.Core.Models;
using Flow.Core.Presets;

namespace Flow.Core.Pricing;

/// <summary>
/// Model wyceny (koszt + marża):
/// <list type="bullet">
/// <item>liczba wydruków = ⌈sztuki / sztuk na wydruk⌉</item>
/// <item>materiał = Σ gramy × cena/kg × wydruki</item>
/// <item>maszyna = (prąd + amortyzacja + serwis) × godziny druku</item>
/// <item>ryzyko = (materiał + maszyna) × % nieudanych wydruków</item>
/// <item>praca = (przygotowanie + obróbka × sztuki) × stawka</item>
/// <item>koszt = materiał + maszyna + ryzyko + praca + dodatki</item>
/// <item>cena = koszt × (1 + marża) − rabat ilościowy</item>
/// </list>
/// Na poziomie zlecenia: rabat, pakowanie, wysyłka, minimum zamówienia, VAT.
/// </summary>
public static class PricingEngine
{
    public static decimal Round2(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);

    public static ItemCalculation CalculateItem(QuoteItem item, Quote quote)
    {
        var warnings = new List<string>();
        int quantity = Math.Max(0, item.Quantity);
        int perPrint = Math.Max(1, item.PiecesPerPrint);
        int prints = quantity == 0 ? 0 : (int)Math.Ceiling(quantity / (double)perPrint);

        decimal hoursPerPrint = Math.Max(0, item.PrintTimeMinutes) / 60m;
        decimal totalHours = hoursPerPrint * prints;

        // Materiały
        var materials = item.FilamentUsages.Select(u =>
        {
            decimal total = Math.Max(0, u.Grams) * prints;
            return new MaterialLine
            {
                Name = string.IsNullOrWhiteSpace(u.FilamentName) ? "(nie wybrano)" : u.FilamentName,
                MaterialType = u.MaterialType,
                ColorHex = u.ColorHex,
                GramsPerPrint = u.Grams,
                TotalGrams = total,
                PricePerKg = u.PricePerKg,
                Cost = total / 1000m * u.PricePerKg
            };
        }).ToList();
        decimal materialCost = materials.Sum(m => m.Cost);
        decimal totalGrams = materials.Sum(m => m.TotalGrams);

        // Maszyna + komora grzana (czysta addytywność) + Multi-Nozzle + AMS + suszenie
        decimal basePrinterWatts = Math.Max(0, item.PrinterPowerWatts);
        if (item.PrinterHasHeatedChamber && item.UseHeatedChamber)
            basePrinterWatts += Math.Max(0, item.PrinterChamberHeatingDeltaWatts);

        decimal multiNozzleWatts = item.PrinterMultiNozzleEnabled && item.UseMultiNozzle
            ? Math.Max(0, item.PrinterMultiNozzlePowerWatts)
            : 0m;
        decimal amsFeedWatts = item.AmsUsages
            .Where(a => a.IsFeedEnabled)
            .Sum(a => Math.Max(0, a.FeedPowerWatts));
        decimal effectivePowerWatts = basePrinterWatts + multiNozzleWatts + amsFeedWatts;

        decimal amsDryingWh = item.AmsUsages
            .Where(a => a.SupportsDrying && a.IsDryingEnabled)
            .Sum(a => Math.Max(0, a.DryingPowerWatts) * Math.Max(0, a.DryingHours));
        decimal externalDryingWh = item.UseExternalDrying
            ? Math.Max(0, item.DryingPowerWatts) * Math.Max(0, item.DryingHours)
            : 0m;

        decimal energyKwh = ((effectivePowerWatts * totalHours) + amsDryingWh + externalDryingWh) / 1000m;
        decimal energyCost = energyKwh * quote.ElectricityPricePerKwh;
        decimal amortization = item.PrinterAmortizationPerHour * totalHours;
        decimal maintenance = item.PrinterMaintenancePerHour * totalHours;

        decimal failureCost = (materialCost + energyCost + amortization + maintenance) * quote.FailureRatePercent / 100m;

        // Praca
        decimal laborMinutes = Math.Max(0, item.PrepMinutes) + Math.Max(0, item.PostProcessMinutesPerPiece) * quantity;
        decimal laborCost = laborMinutes / 60m * quote.LaborRatePerHour;

        decimal extraCost = Math.Max(0, item.ExtraCostPerPiece) * quantity;

        decimal totalCost = materialCost + energyCost + amortization + maintenance + failureCost + laborCost + extraCost;
        decimal marginAmount = totalCost * quote.MarginPercent / 100m;
        decimal priceBeforeDiscount = totalCost + marginAmount;
        decimal discountPercent = Math.Clamp(item.QuantityDiscountPercent, 0m, 100m);
        decimal discountAmount = priceBeforeDiscount * discountPercent / 100m;
        decimal priceAfterDiscount = priceBeforeDiscount - discountAmount;

        decimal unitNet = quantity > 0 ? Round2(priceAfterDiscount / quantity) : 0m;
        decimal netTotal = unitNet * quantity;

        // Ostrzeżenia
        if (item.PrinterId == null && string.IsNullOrEmpty(item.PrinterName)) warnings.Add("Nie wybrano drukarki.");
        if (item.PrintTimeMinutes <= 0) warnings.Add("Brak czasu druku.");
        if (item.FilamentUsages.Count == 0) warnings.Add("Brak filamentu.");
        if (item.FilamentUsages.Any(u => u.FilamentId == null && string.IsNullOrEmpty(u.FilamentName)))
            warnings.Add("Nie wybrano filamentu w jednym z wierszy.");
        if (item.PrinterId != null || !string.IsNullOrEmpty(item.PrinterName))
        {
            foreach (var type in item.FilamentUsages.Select(u => u.MaterialType).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var w = MaterialTypes.CheckPrinterCompatibility(type, item.PrinterIsEnclosed, item.PrinterHasHeatedChamber);
                if (w != null) warnings.Add(w);
            }
        }

        return new ItemCalculation
        {
            Item = item,
            Quantity = quantity,
            PiecesPerPrint = perPrint,
            Prints = prints,
            PrintHoursPerPrint = hoursPerPrint,
            TotalPrintHours = totalHours,
            Materials = materials,
            TotalGrams = totalGrams,
            MaterialCost = materialCost,
            PowerWatts = effectivePowerWatts,
            EnergyKwh = energyKwh,
            EnergyCost = energyCost,
            AmortizationCost = amortization,
            MaintenanceCost = maintenance,
            FailureRatePercent = quote.FailureRatePercent,
            FailureCost = failureCost,
            LaborMinutes = laborMinutes,
            LaborCost = laborCost,
            ExtraCost = extraCost,
            TotalCost = totalCost,
            CostPerPiece = quantity > 0 ? totalCost / quantity : 0m,
            MarginPercent = quote.MarginPercent,
            MarginAmount = marginAmount,
            PriceBeforeDiscount = priceBeforeDiscount,
            DiscountPercent = discountPercent,
            DiscountAmount = discountAmount,
            UnitPriceNet = unitNet,
            NetTotal = netTotal,
            Warnings = warnings
        };
    }

    public static QuoteCalculation Calculate(Quote quote)
    {
        var items = quote.Items.Select(i => CalculateItem(i, quote)).ToList();

        decimal itemsNet = items.Sum(i => i.NetTotal);
        decimal discountPercent = quote.UseOrderDiscountAmount ? 0m : Math.Clamp(quote.DiscountPercent, 0m, 100m);
        decimal discountAmount = quote.UseOrderDiscountAmount
            ? Round2(Math.Clamp(quote.DiscountAmount, 0m, itemsNet))
            : Round2(itemsNet * discountPercent / 100m);
        decimal packaging = Round2(Math.Max(0, quote.PackagingCost));
        decimal shipping = Round2(Math.Max(0, quote.ShippingCost));
        decimal subtotal = itemsNet - discountAmount + packaging + shipping;
        decimal minimum = Math.Max(0, quote.MinimumOrderValue);
        decimal surcharge = items.Count > 0 && subtotal < minimum ? Round2(minimum - subtotal) : 0m;
        decimal totalNet = subtotal + surcharge;
        decimal vat = Round2(totalNet * quote.VatRate / 100m);

        decimal itemsCost = items.Sum(i => i.TotalCost);

        var summary = items.SelectMany(i => i.Materials)
            .GroupBy(m => (m.Name, m.MaterialType, m.ColorHex))
            .Select(g => new MaterialSummaryLine
            {
                Name = g.Key.Name,
                MaterialType = g.Key.MaterialType,
                ColorHex = g.Key.ColorHex,
                Grams = g.Sum(m => m.TotalGrams),
                Cost = g.Sum(m => m.Cost)
            })
            .OrderByDescending(m => m.Grams)
            .ToList();

        return new QuoteCalculation
        {
            Items = items,
            ItemsNet = itemsNet,
            DiscountPercent = discountPercent,
            DiscountAmount = discountAmount,
            PackagingCost = packaging,
            ShippingCost = shipping,
            SubtotalNet = subtotal,
            MinimumOrderValue = minimum,
            MinimumOrderSurcharge = surcharge,
            TotalNet = totalNet,
            VatRate = quote.VatRate,
            VatAmount = vat,
            TotalGross = totalNet + vat,
            ItemsCost = itemsCost,
            TotalCost = itemsCost + packaging + shipping,
            TotalPrintHours = items.Sum(i => i.TotalPrintHours),
            TotalGrams = items.Sum(i => i.TotalGrams),
            TotalEnergyKwh = items.Sum(i => i.EnergyKwh),
            TotalMaterialCost = items.Sum(i => i.MaterialCost),
            TotalMachineCost = items.Sum(i => i.MachineCost),
            TotalLaborCost = items.Sum(i => i.LaborCost),
            TotalFailureCost = items.Sum(i => i.FailureCost),
            TotalExtraCost = items.Sum(i => i.ExtraCost),
            TotalPieces = items.Sum(i => i.Quantity),
            MaterialSummary = summary
        };
    }

    /// <summary>
    /// Pobór mocy dla pozycji: wybieramy najbardziej wymagający materiał
    /// (najwyższy profil mocy), bo to on decyduje o temperaturach stołu i dyszy.
    /// </summary>
    public static decimal ResolvePowerWatts(Printer printer, IEnumerable<string> materialTypes)
    {
        var types = materialTypes.Where(t => !string.IsNullOrWhiteSpace(t)).ToList();
        if (types.Count == 0) return printer.GetPowerWatts(null);
        return types.Max(printer.GetPowerWatts);
    }

    /// <summary>Kopiuje parametry drukarki do pozycji (migawka do historii).</summary>
    public static void ApplyPrinter(QuoteItem item, Printer? printer)
    {
        if (printer == null)
        {
            item.PrinterId = null;
            item.PrinterName = "";
            item.PrinterAmortizationPerHour = 0;
            item.PrinterMaintenancePerHour = 0;
            item.PrinterPowerWatts = 0;
            item.PrinterIsEnclosed = false;
            item.PrinterHasHeatedChamber = false;
            item.UseHeatedChamber = false;
            item.HeatedChamberPowerWatts = 0;
            item.PrinterChamberHeatingDeltaWatts = 0;
            item.IsPowerWattsManual = false;
            item.PrinterMultiNozzleEnabled = false;
            item.PrinterMultiNozzlePowerWatts = 0;
            item.UseMultiNozzle = false;
            item.AmsUsages.Clear();
            return;
        }
        item.PrinterId = printer.Id;
        item.PrinterName = printer.DisplayName;
        item.PrinterAmortizationPerHour = Math.Round(printer.AmortizationPerHour, 4);
        item.PrinterMaintenancePerHour = printer.MaintenanceCostPerHour;
        item.PrinterIsEnclosed = printer.IsEnclosed;
        item.PrinterHasHeatedChamber = printer.HasHeatedChamber;
        item.PrinterChamberHeatingDeltaWatts = printer.ChamberHeatingDeltaWatts;
        item.IsPowerWattsManual = false;
        item.PrinterMultiNozzleEnabled = printer.MultiNozzleEnabled;
        item.PrinterMultiNozzlePowerWatts = printer.MultiNozzlePowerWatts;
        if (!printer.MultiNozzleEnabled)
            item.UseMultiNozzle = false;

        item.AmsUsages.Clear();
        decimal defaultHours = item.PrintTimeMinutes > 0 ? Math.Round(item.PrintTimeMinutes / 60m, 2) : 4m;
        for (int i = 0; i < printer.AmsUnits.Count; i++)
        {
            var u = printer.AmsUnits[i];
            item.AmsUsages.Add(new QuoteItemAmsUsage
            {
                SortOrder = i,
                UnitName = printer.AmsUnits.Count > 1 ? $"{u.DisplayName} #{i + 1}" : u.DisplayName,
                UnitType = u.UnitType,
                FeedPowerWatts = u.FeedPowerWatts,
                DryingPowerWatts = u.DryingPowerWatts,
                IsFeedEnabled = i == 0,
                IsDryingEnabled = false,
                DryingHours = defaultHours
            });
        }

        if (!printer.HasHeatedChamber)
        {
            item.UseHeatedChamber = false;
            item.HeatedChamberPowerWatts = 0;
        }
        else if (item.FilamentUsages.Any(u =>
            BambuLabPresets.IsHighTempEngineering(u.MaterialType) ||
            MaterialTypes.Find(u.MaterialType)?.Chamber == ChamberRequirement.HeatedChamber))
        {
            item.UseHeatedChamber = true;
        }
        item.PrinterPowerWatts = ResolvePowerWatts(printer, item.FilamentUsages.Select(u => u.MaterialType));
    }
}
