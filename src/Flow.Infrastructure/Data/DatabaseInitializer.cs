using Flow.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Flow.Infrastructure.Data;

public static class DatabaseInitializer
{
    public static void Initialize()
    {
        AppPaths.EnsureDirectories();
        using var ctx = FlowDbContext.Create();
        ctx.Database.Migrate();
        EnsureSchema(ctx);
        Seed(ctx);
    }

    public static void EnsureSchema(FlowDbContext ctx)
    {
        TryAddColumn(ctx, "QuoteItems", "UseHeatedChamber", "INTEGER NOT NULL DEFAULT 0");
        TryAddColumn(ctx, "QuoteItems", "HeatedChamberPowerWatts", "REAL NOT NULL DEFAULT 0");
        TryAddColumn(ctx, "QuoteItems", "UseExternalDrying", "INTEGER NOT NULL DEFAULT 0");
        TryAddColumn(ctx, "QuoteItems", "DryingHours", "REAL NOT NULL DEFAULT 4");
        TryAddColumn(ctx, "QuoteItems", "DryingPowerWatts", "REAL NOT NULL DEFAULT 60");

        // Rozszerzenia Multi-Nozzle i AMS + presety Bambu Lab v1.2
        TryAddColumn(ctx, "Printers", "MultiNozzleEnabled", "INTEGER NOT NULL DEFAULT 0");
        TryAddColumn(ctx, "Printers", "MultiNozzlePowerWatts", "REAL NOT NULL DEFAULT 75");
        TryAddColumn(ctx, "Printers", "ChamberHeatingDeltaWatts", "REAL NOT NULL DEFAULT 0");
        TryAddColumn(ctx, "Printers", "IdlePowerWatts", "REAL NOT NULL DEFAULT 0");
        TryAddColumn(ctx, "Printers", "PeakPowerWatts", "REAL NOT NULL DEFAULT 0");
        TryAddColumn(ctx, "Printers", "AvgPurgePerSwapGrams", "REAL NOT NULL DEFAULT 0");
        TryAddColumn(ctx, "QuoteItems", "PrinterMultiNozzleEnabled", "INTEGER NOT NULL DEFAULT 0");
        TryAddColumn(ctx, "QuoteItems", "PrinterMultiNozzlePowerWatts", "REAL NOT NULL DEFAULT 0");
        TryAddColumn(ctx, "QuoteItems", "UseMultiNozzle", "INTEGER NOT NULL DEFAULT 0");
        TryAddColumn(ctx, "QuoteItems", "PrinterChamberHeatingDeltaWatts", "REAL NOT NULL DEFAULT 0");
        TryAddColumn(ctx, "QuoteItems", "IsPowerWattsManual", "INTEGER NOT NULL DEFAULT 0");
        TryAddColumn(ctx, "Quotes", "DiscountAmount", "REAL NOT NULL DEFAULT 0");
        TryAddColumn(ctx, "Quotes", "UseOrderDiscountAmount", "INTEGER NOT NULL DEFAULT 0");

        ctx.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS "PrinterAmsUnits" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_PrinterAmsUnits" PRIMARY KEY AUTOINCREMENT,
                "PrinterId" INTEGER NOT NULL,
                "UnitType" INTEGER NOT NULL DEFAULT 0,
                "FeedPowerWatts" REAL NOT NULL DEFAULT 12,
                "DryingPowerWatts" REAL NOT NULL DEFAULT 0,
                CONSTRAINT "FK_PrinterAmsUnits_Printers_PrinterId" FOREIGN KEY ("PrinterId") REFERENCES "Printers" ("Id") ON DELETE CASCADE
            );
            """);

        ctx.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS "QuoteItemAmsUsages" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_QuoteItemAmsUsages" PRIMARY KEY AUTOINCREMENT,
                "QuoteItemId" INTEGER NOT NULL,
                "SortOrder" INTEGER NOT NULL DEFAULT 0,
                "UnitName" TEXT NOT NULL DEFAULT '',
                "UnitType" INTEGER NOT NULL DEFAULT 0,
                "FeedPowerWatts" REAL NOT NULL DEFAULT 12,
                "DryingPowerWatts" REAL NOT NULL DEFAULT 0,
                "IsFeedEnabled" INTEGER NOT NULL DEFAULT 0,
                "IsDryingEnabled" INTEGER NOT NULL DEFAULT 0,
                "DryingHours" REAL NOT NULL DEFAULT 0,
                CONSTRAINT "FK_QuoteItemAmsUsages_QuoteItems_QuoteItemId" FOREIGN KEY ("QuoteItemId") REFERENCES "QuoteItems" ("Id") ON DELETE CASCADE
            );
            """);
    }

    private static void TryAddColumn(FlowDbContext ctx, string table, string column, string definition)
    {
        try
        {
#pragma warning disable EF1002
            ctx.Database.ExecuteSqlRaw($"ALTER TABLE \"{table}\" ADD COLUMN \"{column}\" {definition};");
#pragma warning restore EF1002
        }
        catch
        {
            // Kolumna już istnieje
        }
    }

    private static void Seed(FlowDbContext ctx)
    {
        if (!ctx.CompanySettings.Any())
        {
            var settings = new CompanySettings
            {
                CompanyName = "Moja Firma",
                QuantityDiscountTiers =
                [
                    new QuantityDiscountTier { MinQuantity = 10, DiscountPercent = 5 },
                    new QuantityDiscountTier { MinQuantity = 50, DiscountPercent = 10 },
                    new QuantityDiscountTier { MinQuantity = 100, DiscountPercent = 15 },
                ]
            };
            ctx.CompanySettings.Add(settings);
        }

        ctx.SaveChanges();
    }
}

/// <summary>Dane startowe. Ceny są orientacyjne – zweryfikuj je w zakładkach Filamenty / Drukarki.</summary>
public static class SeedData
{
    public static IEnumerable<Filament> BambuLabFilaments()
    {
        Filament F(string series, string type, string color, string hex, decimal price, decimal density) => new()
        {
            Manufacturer = "Bambu Lab",
            Series = series,
            MaterialType = type,
            ColorName = color,
            ColorHex = hex,
            SpoolPrice = price,
            SpoolWeightGrams = 1000,
            Density = density,
            Diameter = 1.75m
        };

        yield return F("PLA Basic", "PLA", "Czarny", "#000000", 89.99m, 1.26m);
        yield return F("PLA Basic", "PLA", "Biały", "#FFFFFF", 89.99m, 1.26m);
        yield return F("PLA Basic", "PLA", "Szary", "#8E9089", 89.99m, 1.26m);
        yield return F("PLA Basic", "PLA", "Czerwony", "#C12E1F", 89.99m, 1.26m);
        yield return F("PLA Basic", "PLA", "Niebieski", "#0A2989", 89.99m, 1.26m);
        yield return F("PLA Matte", "PLA", "Charcoal (czarny mat)", "#000000", 99.99m, 1.32m);
        yield return F("PLA Matte", "PLA", "Ivory White (biały mat)", "#FFFFFF", 99.99m, 1.32m);
        yield return F("PETG HF", "PETG", "Czarny", "#000000", 89.99m, 1.25m);
        yield return F("PETG HF", "PETG", "Biały", "#FFFFFF", 89.99m, 1.25m);
        yield return F("ABS", "ABS", "Czarny", "#000000", 89.99m, 1.05m);
        yield return F("ASA", "ASA", "Biały", "#FFFFFF", 109.99m, 1.05m);
        yield return F("TPU 95A HF", "TPU", "Czarny", "#000000", 179.99m, 1.22m);
        yield return F("PLA-CF", "PLA-CF", "Czarny", "#000000", 149.99m, 1.22m);
    }

    public static IEnumerable<Printer> BambuLabPrinters()
    {
        static List<PrinterPowerProfile> P(params (string type, decimal watts)[] items) =>
            items.Select(i => new PrinterPowerProfile { MaterialType = i.type, AveragePowerWatts = i.watts }).ToList();

        yield return new Printer
        {
            Manufacturer = "Bambu Lab", Model = "A1", PurchasePrice = 1599m, LifetimeHours = 5000, MaintenanceCostPerHour = 0.40m,
            IsEnclosed = false, HasHeatedChamber = false, BuildVolumeX = 256, BuildVolumeY = 256, BuildVolumeZ = 256,
            MaxNozzleTemperature = 300, MaxFilaments = 1, DefaultPowerWatts = 100,
            PowerProfiles = [.. P(("PLA", 95), ("PETG", 115), ("TPU", 95))],
            Notes = "Otwarta konstrukcja – nieodpowiednia dla ABS/ASA."
        };
        yield return new Printer
        {
            Manufacturer = "Bambu Lab", Model = "P1S", PurchasePrice = 2999m, LifetimeHours = 6000, MaintenanceCostPerHour = 0.50m,
            IsEnclosed = true, HasHeatedChamber = false, BuildVolumeX = 256, BuildVolumeY = 256, BuildVolumeZ = 256,
            MaxNozzleTemperature = 300, MaxFilaments = 4, DefaultPowerWatts = 120,
            PowerProfiles = [.. P(("PLA", 110), ("PETG", 130), ("ABS", 170), ("ASA", 170), ("TPU", 110))]
        };
        yield return new Printer
        {
            Manufacturer = "Bambu Lab", Model = "X1 Carbon", PurchasePrice = 5999m, LifetimeHours = 8000, MaintenanceCostPerHour = 0.60m,
            IsEnclosed = true, HasHeatedChamber = false, BuildVolumeX = 256, BuildVolumeY = 256, BuildVolumeZ = 256,
            MaxNozzleTemperature = 300, MaxFilaments = 4, DefaultPowerWatts = 130,
            PowerProfiles = [.. P(("PLA", 120), ("PETG", 140), ("ABS", 190), ("ASA", 190), ("PA", 200), ("PC", 210), ("PLA-CF", 120))]
        };
        yield return new Printer
        {
            Manufacturer = "Bambu Lab", Model = "H2D", PurchasePrice = 8499m, LifetimeHours = 10000, MaintenanceCostPerHour = 0.80m,
            IsEnclosed = true, HasHeatedChamber = true, MaxChamberTemperature = 65,
            BuildVolumeX = 325, BuildVolumeY = 320, BuildVolumeZ = 325,
            MaxNozzleTemperature = 350, MaxFilaments = 8, DefaultPowerWatts = 180,
            PowerProfiles = [.. P(("PLA", 160), ("PETG", 190), ("ABS", 300), ("ASA", 300), ("PA", 350), ("PA-CF", 350), ("PC", 360))]
        };
    }
}
