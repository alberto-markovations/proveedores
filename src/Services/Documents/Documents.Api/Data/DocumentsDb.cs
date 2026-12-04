using Documents.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Documents.Api.Data;

public sealed class DocumentsDb(DbContextOptions<DocumentsDb> options) : DbContext(options)
{
    public const string Schema = "documents";

    public DbSet<ProviderDocument> Documents => Set<ProviderDocument>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<ProviderDocument>(e =>
        {
            e.ToTable("ProviderDocuments");
            e.HasKey(d => d.Id);
            e.Property(d => d.DocumentType).HasConversion<string>().HasMaxLength(40);
            e.Property(d => d.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(d => d.FileName).HasMaxLength(260).IsRequired();
            e.Property(d => d.ContentType).HasMaxLength(100).IsRequired();
            e.Property(d => d.BlobName).HasMaxLength(500).IsRequired();
            e.Property(d => d.ReviewComment).HasMaxLength(1000);
            e.HasIndex(d => d.ProviderId);
            e.HasIndex(d => d.Status);
        });
    }
}
