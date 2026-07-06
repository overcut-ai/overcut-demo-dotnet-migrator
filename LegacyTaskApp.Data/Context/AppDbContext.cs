using LegacyTaskApp.Data.Configuration;
using LegacyTaskApp.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LegacyTaskApp.Data.Context
{
    public class AppDbContext : IdentityDbContext<AppUser>
    {
        public DbSet<TaskItem> TaskItems => Set<TaskItem>();

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfiguration(new TaskItemConfiguration());

            modelBuilder.Entity<TaskItem>()
                .HasIndex(t => t.Slug)
                .IsUnique();

            modelBuilder.Entity<TaskItem>()
                .Property(t => t.Priority)
                .HasConversion<string>()
                .HasMaxLength(50);

            modelBuilder.Entity<AppUser>()
                .HasMany(u => u.Tasks)
                .WithOne(t => t.Owner)
                .HasForeignKey(t => t.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
