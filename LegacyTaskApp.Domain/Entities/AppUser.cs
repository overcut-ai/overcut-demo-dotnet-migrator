using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Identity;
namespace LegacyTaskApp.Domain.Entities
{
    public class AppUser : IdentityUser
    {
        public string DisplayName { get; set; }
        public DateTime RegisteredAt { get; set; }
        public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
    }
}
