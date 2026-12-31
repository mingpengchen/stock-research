using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace StockResearch.Modules.CompanyDesk.Data;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<StockResearchDbContext>
{
    public StockResearchDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<StockResearchDbContext>();
        optionsBuilder.UseNpgsql(
            "Host=localhost;Port=5432;Database=stockresearch;Username=stockresearch;Password=stockresearch_dev_password",
            npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "shared"));

        return new StockResearchDbContext(optionsBuilder.Options);
    }
}
