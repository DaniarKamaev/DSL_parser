using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace csharp.Data;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AntifraudContext>
{
    public AntifraudContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AntifraudContext>();
        var connectionString = "Host=localhost;Port=5432;Database=testdb;Username=postgres;Password=postgres";
        optionsBuilder.UseNpgsql(connectionString);
        
        return new AntifraudContext(optionsBuilder.Options);
    }
}