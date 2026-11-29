using Flow.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Flow.Infrastructure.Data;

public class FlowDbContext(DbContextOptions<FlowDbContext> options) : DbContext(options)
{
    public DbSet<Filament> Filaments => Set<Filament>();
    public DbSet<Printer> Printers => Set<Printer>();
    public DbSet<PrinterPowerProfile> PrinterPowerProfiles => Set<PrinterPowerProfile>();
    public DbSet<PrinterAmsUnit> PrinterAmsUnits => Set<PrinterAmsUnit>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CompanySettings> CompanySettings => Set<CompanySettings>();
    public DbSet<QuantityDiscountTier> QuantityDiscountTiers => Set<QuantityDiscountTier>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<QuoteItem> QuoteItems => Set<QuoteItem>();
    public DbSet<QuoteItemAmsUsage> QuoteItemAmsUsages => Set<QuoteItemAmsUsage>();
    public DbSet<FilamentUsage> FilamentUsages => Set<FilamentUsage>();

    public static FlowDbContext Create(string? connectionString = null)
    {
        var options = new DbContextOptionsBuilder<FlowDbContext>()
            .UseSqlite(connectionString ?? AppPaths.ConnectionString)
            .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning))
            .Options;
        return new FlowDbContext(options);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite nie obsługuje natywnie decimal – przechowujemy jako REAL, by działało sortowanie i sumy.
        configurationBuilder.Properties<decimal>().HaveConversion<double>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Filament>(e =>
        {
            e.Property(x => x.Manufacturer).HasMaxLength(100);
            e.Property(x => x.Series).HasMaxLength(100);
            e.Property(x => x.MaterialType).HasMaxLength(30);
            e.Property(x => x.ColorName).HasMaxLength(100);
            e.Property(x => x.ColorHex).HasMaxLength(9);
        });

        b.Entity<Printer>(e =>
        {
            e.HasMany(x => x.PowerProfiles).WithOne().HasForeignKey(p => p.PrinterId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.AmsUnits).WithOne().HasForeignKey(a => a.PrinterId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<PrinterAmsUnit>(e =>
        {
            e.Ignore(x => x.SupportsDrying);
            e.Ignore(x => x.DisplayName);
        });

        b.Entity<CompanySettings>(e =>
        {
            e.Property(x => x.Id).ValueGeneratedNever();
            e.HasMany(x => x.QuantityDiscountTiers).WithOne().HasForeignKey(t => t.CompanySettingsId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Quote>(e =>
        {
            e.HasIndex(x => new { x.Year, x.Month, x.Sequence }).IsUnique();
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Items).WithOne().HasForeignKey(i => i.QuoteId).OnDelete(DeleteBehavior.Cascade);
            e.Ignore(x => x.FileSafeNumber);
        });

        b.Entity<QuoteItem>(e =>
        {
            e.HasMany(x => x.FilamentUsages).WithOne().HasForeignKey(u => u.QuoteItemId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.AmsUsages).WithOne().HasForeignKey(a => a.QuoteItemId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Printer>().WithMany().HasForeignKey(x => x.PrinterId).OnDelete(DeleteBehavior.SetNull);
            e.Ignore(x => x.PrintHours);
            e.Ignore(x => x.PrintMinutes);
            e.Ignore(x => x.HasSourceFile);
            e.Ignore(x => x.HasAmsUnits);
            e.Ignore(x => x.CachedNetTotal);
            e.Ignore(x => x.HasConfigurationWarning);
            e.Ignore(x => x.ConfigurationWarningTooltip);
        });

        b.Entity<QuoteItemAmsUsage>(e =>
        {
            e.Ignore(x => x.SupportsDrying);
        });

        b.Entity<FilamentUsage>(e =>
        {
            e.HasOne<Filament>().WithMany().HasForeignKey(x => x.FilamentId).OnDelete(DeleteBehavior.SetNull);
        });
    }
}

/// <summary>Używane przez narzędzie „dotnet ef” przy tworzeniu migracji.</summary>
public sealed class DesignTimeFlowDbContextFactory : IDesignTimeDbContextFactory<FlowDbContext>
{
    public FlowDbContext CreateDbContext(string[] args) => FlowDbContext.Create("Data Source=design.db");
}
