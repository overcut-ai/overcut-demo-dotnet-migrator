using System;
namespace LegacyTaskApp.Domain.Entities
{
    public abstract class BaseEntity
    {
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public virtual string GetEntityType() => nameof(BaseEntity);
        public virtual void OnCreating() { CreatedAt = DateTime.UtcNow; }
    }
}
