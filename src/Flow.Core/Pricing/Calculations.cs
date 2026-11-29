using Flow.Core.Models;

namespace Flow.Core.Pricing;

public sealed class MaterialLine
{
    public required string Name { get; init; }
    public required string MaterialType { get; init; }
    public required string ColorHex { get; init; }
    public decimal GramsPerPrint { get; init; }
    public decimal TotalGrams { get; init; }
    public decimal PricePerKg { get; init; }
    public decimal Cost { get; init; }
}

/// <summary>Pełny rozkład kosztów jednej pozycji wyceny.</summary>
public sealed class ItemCalculation
{
    public required QuoteItem Item { get; init; }
    public int Quantity { get; init; }
    public int PiecesPerPrint { get; init; }
    public int Prints { get; init; }
    public decimal PrintHoursPerPrint { get; init; }
    public decimal TotalPrintHours { get; init; }

    public IReadOnlyList<MaterialLine> Materials { get; init; } = [];
    public decimal TotalGrams { get; init; }
    public decimal MaterialCost { get; init; }

    public decimal PowerWatts { get; init; }
    public decimal EnergyKwh { get; init; }
    public decimal EnergyCost { get; init; }
    public decimal AmortizationCost { get; init; }
    public decimal MaintenanceCost { get; init; }
    public decimal MachineCost => EnergyCost + AmortizationCost + MaintenanceCost;

    public decimal FailureRatePercent { get; init; }
    public decimal FailureCost { get; init; }

    public decimal LaborMinutes { get; init; }
    public decimal LaborCost { get; init; }
    public decimal ExtraCost { get; init; }

    public decimal TotalCost { get; init; }
    public decimal CostPerPiece { get; init; }

    public decimal MarginPercent { get; init; }
    public decimal MarginAmount { get; init; }
    public decimal PriceBeforeDiscount { get; init; }
    public decimal DiscountPercent { get; init; }
    public decimal DiscountAmount { get; init; }

    public decimal UnitPriceNet { get; init; }
    public decimal NetTotal { get; init; }
    public decimal Profit => NetTotal - TotalCost;

    public IReadOnlyList<string> Warnings { get; init; } = [];
}

public sealed class MaterialSummaryLine
{
    public required string Name { get; init; }
    public required string MaterialType { get; init; }
    public required string ColorHex { get; init; }
    public decimal Grams { get; init; }
    public decimal Cost { get; init; }
}

/// <summary>Podsumowanie całej wyceny.</summary>
public sealed class QuoteCalculation
{
    public IReadOnlyList<ItemCalculation> Items { get; init; } = [];
    public decimal ItemsNet { get; init; }
    public decimal DiscountPercent { get; init; }
    public decimal DiscountAmount { get; init; }
    public decimal PackagingCost { get; init; }
    public decimal ShippingCost { get; init; }
    public decimal SubtotalNet { get; init; }
    public decimal MinimumOrderValue { get; init; }
    public decimal MinimumOrderSurcharge { get; init; }
    public decimal TotalNet { get; init; }
    public decimal VatRate { get; init; }
    public decimal VatAmount { get; init; }
    public decimal TotalGross { get; init; }

    public decimal ItemsCost { get; init; }
    public decimal TotalCost { get; init; }
    public decimal Profit => TotalNet - TotalCost;
    public decimal ProfitPercentOfNet => TotalNet > 0 ? Profit / TotalNet * 100m : 0m;

    public decimal TotalPrintHours { get; init; }
    public decimal TotalGrams { get; init; }
    public decimal TotalEnergyKwh { get; init; }
    public decimal TotalMaterialCost { get; init; }
    public decimal TotalMachineCost { get; init; }
    public decimal TotalLaborCost { get; init; }
    public decimal TotalFailureCost { get; init; }
    public decimal TotalExtraCost { get; init; }
    public int TotalPieces { get; init; }
    public IReadOnlyList<MaterialSummaryLine> MaterialSummary { get; init; } = [];
}
