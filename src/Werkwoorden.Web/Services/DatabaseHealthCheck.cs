using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Werkwoorden.Infrastructure;

namespace Werkwoorden.Web.Services;

/// <summary>
/// For the hosting's health check (<c>/healthz</c>): the database answers. Content needs no check here,
/// because the site does not start with broken content.
/// </summary>
public sealed class DatabaseHealthCheck(IDbContextFactory<WerkwoordenDbContext> factory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("The database cannot be reached.");
    }
}
