using System;
namespace LegacyTaskApp.Domain.Entities
{
    public abstract class AuditableEntity : BaseEntity
    {
        public DateTime UpdatedAt { get; set; }
        public string? CreatedBy { get; set; }
        public override void OnCreating() { base.OnCreating(); UpdatedAt = DateTime.UtcNow; }
        public virtual void OnUpdating() { UpdatedAt = DateTime.UtcNow; }
    }
}
