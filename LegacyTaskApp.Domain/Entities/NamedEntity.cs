using System.ComponentModel.DataAnnotations;
namespace LegacyTaskApp.Domain.Entities
{
    public abstract class NamedEntity : AuditableEntity
    {
        [Required, MaxLength(200)]
        public string Name { get; set; }
        public string Slug { get; set; }
        public override string GetEntityType() => nameof(NamedEntity);
        public virtual string GetDisplayName() => Name;
    }
}
