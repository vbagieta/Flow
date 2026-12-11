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
            // Kolumna juĹĽ istnieje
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

