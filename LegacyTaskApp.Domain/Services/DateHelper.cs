using System;

namespace LegacyTaskApp.Domain.Services
{
    // Pitfall (Req 13.2, 13.3): static class — no interface, not injectable via DI.
    // Migration agent must decide whether to introduce an interface and register it.
    public static class DateHelper
    {
        public static bool IsOverdue(DateTime? dueDate) =>
            dueDate.HasValue && dueDate.Value < DateTime.UtcNow;

        public static bool IsDueSoon(DateTime? dueDate, int windowDays = 3) =>
            dueDate.HasValue &&
            dueDate.Value >= DateTime.UtcNow &&
            dueDate.Value <= DateTime.UtcNow.AddDays(windowDays);

        public static string GetRelativeLabel(DateTime? dueDate)
        {
            if (!dueDate.HasValue) return "No due date";
            if (IsOverdue(dueDate)) return "Overdue";
            if (IsDueSoon(dueDate, 0)) return "Due today";
            if (IsDueSoon(dueDate)) return "Due soon";
            var days = (int)(dueDate.Value - DateTime.UtcNow).TotalDays;
            return $"Due in {days} days";
        }
    }
}
