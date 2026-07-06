using System;
using LegacyTaskApp.Domain.Enums;
namespace LegacyTaskApp.Domain.Entities
{
    public class TaskItem : NamedEntity
    {
        public string Title => Name;
        public string? Description { get; set; }
        public DateTime? DueDate { get; set; }
        public Priority Priority { get; set; }
        public bool IsCompleted { get; set; }
        public string? OwnerId { get; set; }
        public AppUser? Owner { get; set; }

        public override string GetEntityType() => nameof(TaskItem);
        public override string GetDisplayName() => $"[{Priority}] {Name}";

        // Pitfall (Req 15.2): Originally designed to directly instantiate AppDbContext,
        // but Domain cannot reference Data without a circular dependency.
        // A real legacy codebase would have this coupling.
        public bool HasOverdueSibling()
        {
            throw new InvalidOperationException(
                "HasOverdueSibling requires direct DbContext instantiation — circular dependency pitfall. " +
                "In the original legacy code this called: new AppDbContext(new DbContextOptions<AppDbContext>())");
        }
    }
}
