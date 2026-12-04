using Microsoft.EntityFrameworkCore;
using Providers.Api.Domain;

namespace Providers.Api.Data;

public sealed class ProvidersDb(DbContextOptions<ProvidersDb> options) : DbContext(options)
{
    public const string Schema = "providers";

    public DbSet<Provider> Providers => Set<Provider>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Provider>(e =>
        {
            e.ToTable("Providers");
            e.HasKey(p => p.Id);
            e.Property(p => p.LegalName).HasMaxLength(300).IsRequired();
            e.Property(p => p.TradeName).HasMaxLength(300);
            e.Property(p => p.TaxId).HasMaxLength(30).IsRequired();
            e.Property(p => p.Country).HasMaxLength(2).IsFixedLength().IsRequired();
            e.Property(p => p.Category).HasMaxLength(100);
            e.Property(p => p.Address).HasMaxLength(400);
            e.Property(p => p.City).HasMaxLength(100);
            e.Property(p => p.ContactName).HasMaxLength(200).IsRequired();
            e.Property(p => p.ContactEmail).HasMaxLength(256).IsRequired();
            e.Property(p => p.ContactPhone).HasMaxLength(50);
            e.Property(p => p.Website).HasMaxLength(300);
            e.Property(p => p.BankName).HasMaxLength(100);
            e.Property(p => p.BankAccountNumber).HasMaxLength(50);
            e.Property(p => p.BankInterbankCode).HasMaxLength(50);
            e.Property(p => p.BankAccountCurrency).HasMaxLength(3);
            e.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(p => p.InternalNotes).HasMaxLength(2000);
            e.HasIndex(p => new { p.Country, p.TaxId }).IsUnique();
            e.HasIndex(p => p.Status);
        });
    }
}
