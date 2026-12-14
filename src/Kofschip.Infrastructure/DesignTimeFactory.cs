using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Kofschip.Infrastructure;

/// <summary>Lets `dotnet ef migrations add` create the context without starting the web app.</summary>
public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<KofschipDbContext>
{
    public KofschipDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<KofschipDbContext>().UseSqlite("Data Source=kofschip.db").Options);
}
