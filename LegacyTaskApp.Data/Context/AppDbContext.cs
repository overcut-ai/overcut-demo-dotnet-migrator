using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using LegacyTaskApp.Data.Configuration;
using LegacyTaskApp.Domain.Entities;
using LegacyTaskApp.Domain.Enums;

namespace LegacyTaskApp.Data.Context
{
    public class AppDbContext : IdentityDbContext<AppUser>
    {
        public DbSet<TaskItem> TaskItems { get; set; }

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // Pitfall (Req 8.4): EnableSensitiveDataLogging called unconditionally —
        // exposes parameter values in logs in all environments including production.
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
                optionsBuilder.EnableSensitiveDataLogging(true);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder); // Required for Identity tables

            modelBuilder.ApplyConfiguration(new TaskItemConfiguration());

            // Pitfall (Req 8.1): HasAlternateKey behavior changed in EF Core 5+ —
            // in EF Core 3.x this creates a unique constraint; migration agents must
            // verify whether the alternate key semantics are preserved after upgrade.
            modelBuilder.Entity<TaskItem>()
                .HasAlternateKey(t => t.Slug);

            // Pitfall (Req 8.2): HasConversion<string>() for enum-to-string —
            // the API surface and behavior changed in EF Core 6; agents must
            // evaluate whether to migrate to the new EnumToStringConverter<T> pattern.
            modelBuilder.Entity<TaskItem>()
                .Property(t => t.Priority)
                .HasConversion<string>();

            // AppUser → TaskItems one-to-many relationship
            modelBuilder.Entity<AppUser>()
                .HasMany(u => u.Tasks)
                .WithOne(t => t.Owner)
                .HasForeignKey(t => t.OwnerId);
        }
    }
}
