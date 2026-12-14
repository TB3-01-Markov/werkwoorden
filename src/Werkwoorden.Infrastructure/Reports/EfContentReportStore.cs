using Werkwoorden.Domain.Reports;
using Microsoft.EntityFrameworkCore;

namespace Werkwoorden.Infrastructure.Reports;

/// <summary>Saves reports with a short-lived DbContext per call (safe inside long Blazor circuits).</summary>
public sealed class EfContentReportStore(IDbContextFactory<WerkwoordenDbContext> factory) : IContentReportStore
{
    public async Task AddAsync(ContentReport report, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(report);
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        db.ContentReports.Add(report);
        await db.SaveChangesAsync(cancellationToken);
    }
}
