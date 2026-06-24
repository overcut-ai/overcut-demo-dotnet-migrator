using LegacyTaskApp.Data.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LegacyTaskApp.Data.Factories
{
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            // Pitfall: connection string hard-coded for CLI (Req 19)
            optionsBuilder.UseSqlServer(
                "Server=localhost,1433;Database=LegacyTaskDb;User Id=sa;Password=YourStrong!Passw0rd;");
            return new AppDbContext(optionsBuilder.Options);
        }
    }
}
