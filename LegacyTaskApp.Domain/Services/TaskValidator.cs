using System;
using System.Collections.Generic;
using LegacyTaskApp.Domain.Entities;
using LegacyTaskApp.Domain.Enums;

namespace LegacyTaskApp.Domain.Services
{
    // Pitfall (Req 13.1, 13.3): static class — no interface, not injectable via DI.
    // Migration agent must decide whether to introduce an interface and register it.
    public static class TaskValidator
    {
        public static bool ValidateTitle(string title) =>
            !string.IsNullOrWhiteSpace(title) && title.Length <= 200;

        public static bool ValidateDueDate(DateTime? dueDate) =>
            !dueDate.HasValue || dueDate.Value > DateTime.UtcNow.AddMinutes(-1);

        public static bool ValidatePriority(int priority) =>
            Enum.IsDefined(typeof(Priority), priority);

        public static bool ValidateDescription(string? description) =>
            description == null || description.Length <= 2000;

        public static IEnumerable<string> GetValidationErrors(TaskItem task)
        {
            var errors = new List<string>();
            if (!ValidateTitle(task.Name))
                errors.Add("Title is required and must be 200 characters or fewer.");
            if (!ValidateDueDate(task.DueDate))
                errors.Add("Due date cannot be in the past.");
            if (!ValidatePriority((int)task.Priority))
                errors.Add("Priority must be Low, Medium, or High.");
            if (!ValidateDescription(task.Description))
                errors.Add("Description must be 2000 characters or fewer.");
            return errors;
        }
    }
}
