using Werkwoorden.Domain.Reports;
using Microsoft.EntityFrameworkCore;

namespace Werkwoorden.Infrastructure;

/// <summary>User data only (content lives in JSON files). MVP: content reports; v2 adds accounts and progress.</summary>
public sealed class WerkwoordenDbContext(DbContextOptions<WerkwoordenDbContext> options) : DbContext(options)
{
    public DbSet<ContentReport> ContentReports => Set<ContentReport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.Entity<ContentReport>(report =>
        {
            report.ToTable("ContentReports");
            report.Property(r => r.ItemId).HasMaxLength(100).IsRequired();
            report.Property(r => r.Comment).HasMaxLength(ContentReport.MaxCommentLength);
            report.Property(r => r.UserId).HasMaxLength(450);
            report.HasIndex(r => r.ItemId);
        });
    }
}
