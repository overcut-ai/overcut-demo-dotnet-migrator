using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using LegacyTaskApp.Domain.Entities;
using LegacyTaskApp.Domain.Enums;

namespace LegacyTaskApp.Data.Configuration
{
    // Pitfall (Req 15.1): IEntityTypeConfiguration mixed with business logic
    public class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
    {
        public void Configure(EntityTypeBuilder<TaskItem> builder)
        {
            builder.ToTable("TaskItems");
            builder.Property(t => t.Name).IsRequired().HasMaxLength(200);
            builder.Property(t => t.Description).IsRequired(false).HasMaxLength(2000);
            builder.Property(t => t.CreatedBy).IsRequired(false);
        }

        // Business logic in a data configuration class — mixed concerns pitfall
        public DateTime ComputeDefaultDueDate() => DateTime.UtcNow.AddDays(7);

        public string GetPriorityLabel(Priority priority) => priority switch
        {
            Priority.High   => "🔴 High",
            Priority.Medium => "🟡 Medium",
            _               => "🟢 Low"
        };
    }
}
