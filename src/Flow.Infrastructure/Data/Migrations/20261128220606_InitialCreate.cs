using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Flow.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CompanySettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false),
                    CompanyName = table.Column<string>(type: "TEXT", nullable: false),
                    Street = table.Column<string>(type: "TEXT", nullable: false),
                    PostalCode = table.Column<string>(type: "TEXT", nullable: false),
                    City = table.Column<string>(type: "TEXT", nullable: false),
                    Nip = table.Column<string>(type: "TEXT", nullable: false),
                    Phone = table.Column<string>(type: "TEXT", nullable: false),
                    Email = table.Column<string>(type: "TEXT", nullable: false),
                    Website = table.Column<string>(type: "TEXT", nullable: false),
                    BankName = table.Column<string>(type: "TEXT", nullable: false),
                    BankAccount = table.Column<string>(type: "TEXT", nullable: false),
                    Logo = table.Column<byte[]>(type: "BLOB", nullable: true),
                    ElectricityPricePerKwh = table.Column<double>(type: "REAL", nullable: false),
                    LaborRatePerHour = table.Column<double>(type: "REAL", nullable: false),
                    DefaultMarginPercent = table.Column<double>(type: "REAL", nullable: false),
                    FailureRatePercent = table.Column<double>(type: "REAL", nullable: false),
                    DefaultVatRate = table.Column<double>(type: "REAL", nullable: false),
                    QuoteValidityDays = table.Column<int>(type: "INTEGER", nullable: false),
                    DefaultPackagingCost = table.Column<double>(type: "REAL", nullable: false),
                    DefaultShippingCost = table.Column<double>(type: "REAL", nullable: false),
                    MinimumOrderValue = table.Column<double>(type: "REAL", nullable: false),
                    DefaultPrepMinutes = table.Column<double>(type: "REAL", nullable: false),
                    DefaultPostProcessMinutesPerPiece = table.Column<double>(type: "REAL", nullable: false),
                    ApplyQuantityDiscountsByDefault = table.Column<bool>(type: "INTEGER", nullable: false),
                    ClientPdfFooter = table.Column<string>(type: "TEXT", nullable: false),
                    ClientPdfTerms = table.Column<string>(type: "TEXT", nullable: false),
                    AutomaticBackups = table.Column<bool>(type: "INTEGER", nullable: false),
                    AutomaticBackupsToKeep = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanySettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Customers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    IsCompany = table.Column<bool>(type: "INTEGER", nullable: false),
                    ContactPerson = table.Column<string>(type: "TEXT", nullable: false),
                    Nip = table.Column<string>(type: "TEXT", nullable: false),
                    Street = table.Column<string>(type: "TEXT", nullable: false),
                    PostalCode = table.Column<string>(type: "TEXT", nullable: false),
                    City = table.Column<string>(type: "TEXT", nullable: false),
                    Email = table.Column<string>(type: "TEXT", nullable: false),
                    Phone = table.Column<string>(type: "TEXT", nullable: false),
                    Notes = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Filaments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Manufacturer = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Series = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    MaterialType = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    ColorName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    ColorHex = table.Column<string>(type: "TEXT", maxLength: 9, nullable: false),
                    SpoolPrice = table.Column<double>(type: "REAL", nullable: false),
                    SpoolWeightGrams = table.Column<double>(type: "REAL", nullable: false),
                    Density = table.Column<double>(type: "REAL", nullable: false),
                    Diameter = table.Column<double>(type: "REAL", nullable: false),
                    Notes = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Filaments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Printers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Manufacturer = table.Column<string>(type: "TEXT", nullable: false),
                    Model = table.Column<string>(type: "TEXT", nullable: false),
                    PurchasePrice = table.Column<double>(type: "REAL", nullable: false),
                    ResidualValue = table.Column<double>(type: "REAL", nullable: false),
                    LifetimeHours = table.Column<double>(type: "REAL", nullable: false),
                    MaintenanceCostPerHour = table.Column<double>(type: "REAL", nullable: false),
                    IsEnclosed = table.Column<bool>(type: "INTEGER", nullable: false),
                    HasHeatedChamber = table.Column<bool>(type: "INTEGER", nullable: false),
                    MaxChamberTemperature = table.Column<int>(type: "INTEGER", nullable: false),
                    BuildVolumeX = table.Column<int>(type: "INTEGER", nullable: false),
                    BuildVolumeY = table.Column<int>(type: "INTEGER", nullable: false),
                    BuildVolumeZ = table.Column<int>(type: "INTEGER", nullable: false),
                    MaxNozzleTemperature = table.Column<int>(type: "INTEGER", nullable: false),
                    MaxFilaments = table.Column<int>(type: "INTEGER", nullable: false),
                    DefaultPowerWatts = table.Column<double>(type: "REAL", nullable: false),
                    Notes = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Printers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "QuantityDiscountTiers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CompanySettingsId = table.Column<int>(type: "INTEGER", nullable: false),
                    MinQuantity = table.Column<int>(type: "INTEGER", nullable: false),
                    DiscountPercent = table.Column<double>(type: "REAL", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuantityDiscountTiers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuantityDiscountTiers_CompanySettings_CompanySettingsId",
                        column: x => x.CompanySettingsId,
                        principalTable: "CompanySettings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Quotes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Year = table.Column<int>(type: "INTEGER", nullable: false),
                    Month = table.Column<int>(type: "INTEGER", nullable: false),
                    Sequence = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ValidUntil = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Title = table.Column<string>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    CustomerId = table.Column<int>(type: "INTEGER", nullable: true),
                    VatRate = table.Column<double>(type: "REAL", nullable: false),
                    ElectricityPricePerKwh = table.Column<double>(type: "REAL", nullable: false),
                    LaborRatePerHour = table.Column<double>(type: "REAL", nullable: false),
                    MarginPercent = table.Column<double>(type: "REAL", nullable: false),
                    FailureRatePercent = table.Column<double>(type: "REAL", nullable: false),
                    DiscountPercent = table.Column<double>(type: "REAL", nullable: false),
                    PackagingCost = table.Column<double>(type: "REAL", nullable: false),
                    ShippingCost = table.Column<double>(type: "REAL", nullable: false),
                    MinimumOrderValue = table.Column<double>(type: "REAL", nullable: false),
                    Notes = table.Column<string>(type: "TEXT", nullable: false),
                    InternalNotes = table.Column<string>(type: "TEXT", nullable: false),
                    TotalNet = table.Column<double>(type: "REAL", nullable: false),
                    TotalGross = table.Column<double>(type: "REAL", nullable: false),
                    TotalCost = table.Column<double>(type: "REAL", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Quotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Quotes_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PrinterPowerProfiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PrinterId = table.Column<int>(type: "INTEGER", nullable: false),
                    MaterialType = table.Column<string>(type: "TEXT", nullable: false),
                    AveragePowerWatts = table.Column<double>(type: "REAL", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrinterPowerProfiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrinterPowerProfiles_Printers_PrinterId",
                        column: x => x.PrinterId,
                        principalTable: "Printers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "QuoteItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    QuoteId = table.Column<int>(type: "INTEGER", nullable: false),
                    SortOrder = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    PiecesPerPrint = table.Column<int>(type: "INTEGER", nullable: false),
                    PrintTimeMinutes = table.Column<double>(type: "REAL", nullable: false),
                    PrepMinutes = table.Column<double>(type: "REAL", nullable: false),
                    PostProcessMinutesPerPiece = table.Column<double>(type: "REAL", nullable: false),
                    ExtraCostPerPiece = table.Column<double>(type: "REAL", nullable: false),
                    ExtraCostDescription = table.Column<string>(type: "TEXT", nullable: false),
                    QuantityDiscountPercent = table.Column<double>(type: "REAL", nullable: false),
                    PrinterId = table.Column<int>(type: "INTEGER", nullable: true),
                    PrinterName = table.Column<string>(type: "TEXT", nullable: false),
                    PrinterAmortizationPerHour = table.Column<double>(type: "REAL", nullable: false),
                    PrinterMaintenancePerHour = table.Column<double>(type: "REAL", nullable: false),
                    PrinterPowerWatts = table.Column<double>(type: "REAL", nullable: false),
                    PrinterIsEnclosed = table.Column<bool>(type: "INTEGER", nullable: false),
                    PrinterHasHeatedChamber = table.Column<bool>(type: "INTEGER", nullable: false),
                    SourceFileName = table.Column<string>(type: "TEXT", nullable: false),
                    StoredFileName = table.Column<string>(type: "TEXT", nullable: false),
                    SlicerName = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuoteItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuoteItems_Printers_PrinterId",
                        column: x => x.PrinterId,
                        principalTable: "Printers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_QuoteItems_Quotes_QuoteId",
                        column: x => x.QuoteId,
                        principalTable: "Quotes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FilamentUsages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    QuoteItemId = table.Column<int>(type: "INTEGER", nullable: false),
                    FilamentId = table.Column<int>(type: "INTEGER", nullable: true),
                    FilamentName = table.Column<string>(type: "TEXT", nullable: false),
                    MaterialType = table.Column<string>(type: "TEXT", nullable: false),
                    ColorHex = table.Column<string>(type: "TEXT", nullable: false),
                    PricePerKg = table.Column<double>(type: "REAL", nullable: false),
                    Grams = table.Column<double>(type: "REAL", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FilamentUsages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FilamentUsages_Filaments_FilamentId",
                        column: x => x.FilamentId,
                        principalTable: "Filaments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_FilamentUsages_QuoteItems_QuoteItemId",
                        column: x => x.QuoteItemId,
                        principalTable: "QuoteItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FilamentUsages_FilamentId",
                table: "FilamentUsages",
                column: "FilamentId");

            migrationBuilder.CreateIndex(
                name: "IX_FilamentUsages_QuoteItemId",
                table: "FilamentUsages",
                column: "QuoteItemId");

            migrationBuilder.CreateIndex(
                name: "IX_PrinterPowerProfiles_PrinterId",
                table: "PrinterPowerProfiles",
                column: "PrinterId");

            migrationBuilder.CreateIndex(
                name: "IX_QuantityDiscountTiers_CompanySettingsId",
                table: "QuantityDiscountTiers",
                column: "CompanySettingsId");

            migrationBuilder.CreateIndex(
                name: "IX_QuoteItems_PrinterId",
                table: "QuoteItems",
                column: "PrinterId");

            migrationBuilder.CreateIndex(
                name: "IX_QuoteItems_QuoteId",
                table: "QuoteItems",
                column: "QuoteId");

            migrationBuilder.CreateIndex(
                name: "IX_Quotes_CustomerId",
                table: "Quotes",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_Quotes_Year_Month_Sequence",
                table: "Quotes",
                columns: new[] { "Year", "Month", "Sequence" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FilamentUsages");

            migrationBuilder.DropTable(
                name: "PrinterPowerProfiles");

            migrationBuilder.DropTable(
                name: "QuantityDiscountTiers");

            migrationBuilder.DropTable(
                name: "Filaments");

            migrationBuilder.DropTable(
                name: "QuoteItems");

            migrationBuilder.DropTable(
                name: "CompanySettings");

            migrationBuilder.DropTable(
                name: "Printers");

            migrationBuilder.DropTable(
                name: "Quotes");

            migrationBuilder.DropTable(
                name: "Customers");
        }
    }
}
