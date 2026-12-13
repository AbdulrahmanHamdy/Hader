using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Hader.Infrastructure.Persistence;

public sealed class HaderDbContextFactory : IDesignTimeDbContextFactory<HaderDbContext>
{
    public HaderDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<HaderDbContext>();
        var conn = Environment.GetEnvironmentVariable("HADER_DESIGN_CONNECTION")
            ?? "Server=localhost;Database=HaderDesign;Trusted_Connection=True;TrustServerCertificate=True;";

        optionsBuilder.UseSqlServer(conn, sql =>
            sql.MigrationsAssembly(typeof(HaderDbContext).Assembly.FullName));

        return new HaderDbContext(optionsBuilder.Options);
    }
}
