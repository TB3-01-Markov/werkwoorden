using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Werkwoorden.Infrastructure;

/// <summary>Lets `dotnet ef migrations add` create the context without starting the web app.</summary>
public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<WerkwoordenDbContext>
{
    public WerkwoordenDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<WerkwoordenDbContext>().UseSqlite("Data Source=werkwoorden.db").Options);
}
