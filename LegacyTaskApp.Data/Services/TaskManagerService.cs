using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using LegacyTaskApp.Data.Context;
using LegacyTaskApp.Domain.Entities;
using LegacyTaskApp.Domain.Enums;
using LegacyTaskApp.Data.Modern.Validation;
using LegacyTaskApp.Domain.Services;

namespace LegacyTaskApp.Data.Services
{
    // Pitfall (Req 11, 15, 16): God class — no interface, mixes CRUD, user management,
    // validation, notification formatting, CSV export, and dashboard stats in a single class.
    // Constructor takes concrete DbContext types directly (no repository, no abstraction).
    // Migration agent must detect SRP violations, direct DbContext coupling, and the
    // inability to mock this class without additional tooling.
    public class TaskManagerService  // No interface — Req 16.1, 11.3
    {
        // Pitfall (Req 11.2, 15.2): direct DbContext fields — no repository or UoW pattern
        private readonly AppDbContext _context;
        // Pitfall (Req 11.2): also coupled to MongoDB context — mixed data-store logic in one class
        private readonly MongoDbContext _mongoContext;
        private readonly ITaskValidationService _validationService;

        public TaskManagerService(AppDbContext context, MongoDbContext mongoContext)
            : this(context, mongoContext, new TaskValidationService())
        {
        }

        public TaskManagerService(AppDbContext context, MongoDbContext mongoContext, ITaskValidationService validationService)
        {
            _context            = context;
            _mongoContext       = mongoContext;
            _validationService   = validationService ?? throw new ArgumentNullException(nameof(validationService));
        }

        // ── Task CRUD ─────────────────────────────────────────────────────────────────
        // Pitfall: LINQ queries run directly against DbContext — no repository abstraction

        public IEnumerable<TaskItem> GetAllTasks(string ownerId)
        {
            return _context.TaskItems
                .Where(t => t.OwnerId == ownerId)
                .ToList();
        }

        public TaskItem GetTaskById(int id)
        {
            return _context.TaskItems.FirstOrDefault(t => t.Id == id);
        }

        public TaskItem CreateTask(string title, string description,
            DateTime? dueDate, Priority priority, string ownerId)
        {
            var task = new TaskItem
            {
                Name        = title,
                Description = description,
                DueDate     = dueDate,
                Priority    = priority,
                OwnerId     = ownerId,
                IsCompleted = false,
                Slug        = title?.ToLowerInvariant().Replace(' ', '-')
            };

            // Pitfall: calls lifecycle hook directly — tight coupling to entity hierarchy
            task.OnCreating();

            _context.TaskItems.Add(task);
            _context.SaveChanges();
            return task;
        }

        public void UpdateTask(TaskItem task)
        {
            // Pitfall: calls OnUpdating but only if the concrete type supports it
            if (task is AuditableEntity auditable)
                auditable.OnUpdating();

            _context.TaskItems.Update(task);
            _context.SaveChanges();
        }

        public void DeleteTask(int id)
        {
            var task = GetTaskById(id);
            if (task != null)
            {
                _context.TaskItems.Remove(task);
                _context.SaveChanges();
            }
        }

        // ── User Management ───────────────────────────────────────────────────────────
        // Pitfall: user queries done directly in the God class — not in an identity service

        public AppUser GetUser(string userId)
        {
            return _context.Users.FirstOrDefault(u => u.Id == userId);
        }

        public void UpdateUserDisplayName(string userId, string name)
        {
            var user = GetUser(userId);
            if (user != null)
            {
                user.DisplayName = name;
                _context.Users.Update(user);
                _context.SaveChanges();
            }
        }

        public void DeactivateUser(string userId)
        {
            var user = GetUser(userId);
            if (user != null)
            {
                // Pitfall: direct field mutation — no domain event or audit trail through proper channel
                user.LockoutEnabled = true;
                user.LockoutEnd     = DateTimeOffset.MaxValue;
                _context.Users.Update(user);
                _context.SaveChanges();
            }
        }

        // ── Validation ────────────────────────────────────────────────────────────────
        // Pitfall (Req 13.3): calls static helpers directly — no abstraction layer

        public bool ValidateTask(TaskItem task)
        {
            return _validationService.ValidateTask(task);
        }

        public bool ValidateUser(AppUser user)
        {
            return _validationService.ValidateUser(user);
        }

        // ── Notification Formatting ───────────────────────────────────────────────────
        // Pitfall: presentation-formatting logic inside a data/business service class

        public string FormatDueSoonNotification(TaskItem task)
        {
            // Pitfall: static call to DateHelper — no abstraction
            var label = DateHelper.GetRelativeLabel(task.DueDate);
            return $"Reminder: '{task.Title}' is due soon. Status: {label}.";
        }

        public string FormatOverdueMessage(TaskItem task)
        {
            var days = task.DueDate.HasValue
                ? (int)(DateTime.UtcNow - task.DueDate.Value).TotalDays
                : 0;
            return $"OVERDUE: '{task.Title}' was due {days} day(s) ago. Priority: {task.Priority}.";
        }

        public string FormatCompletionEmail(TaskItem task, AppUser user)
        {
            var displayName = user?.DisplayName ?? user?.UserName ?? "User";
            return $"Hi {displayName},\n\nCongratulations! Your task '{task.Title}' " +
                   $"has been marked as completed on {DateTime.UtcNow:D}.\n\nGreat work!";
        }

        // ── CSV Export ────────────────────────────────────────────────────────────────
        // Pitfall: CSV generation mixed into the same God class as CRUD and validation

        public string ExportTasksToCsv(string ownerId)
        {
            var tasks = GetAllTasks(ownerId);
            var sb    = new StringBuilder();

            sb.AppendLine("Id,Title,Description,DueDate,Priority,IsCompleted,CreatedAt");

            foreach (var task in tasks)
                sb.AppendLine(BuildCsvRow(task));

            return sb.ToString();
        }

        private string BuildCsvRow(TaskItem task)
        {
            // Pitfall: naive CSV serialization — no escaping for commas/quotes in field values
            var dueDate     = task.DueDate.HasValue ? task.DueDate.Value.ToString("yyyy-MM-dd") : "";
            var description = (task.Description ?? "").Replace(",", ";").Replace("\"", "'");
            var title       = (task.Title ?? "").Replace(",", ";").Replace("\"", "'");

            return $"{task.Id},{title},{description},{dueDate},{task.Priority},{task.IsCompleted},{task.CreatedAt:yyyy-MM-dd}";
        }

        // ── Dashboard Stats ───────────────────────────────────────────────────────────
        // Pitfall: dashboard/reporting logic in the same class as CRUD operations

        public double GetCompletionRate(string ownerId)
        {
            var tasks = _context.TaskItems
                .Where(t => t.OwnerId == ownerId)
                .ToList();

            if (!tasks.Any())
                return 0.0;

            var completed = tasks.Count(t => t.IsCompleted);
            return (double)completed / tasks.Count;
        }

        public int GetOverdueCount(string ownerId)
        {
            var tasks = _context.TaskItems
                .Where(t => t.OwnerId == ownerId && !t.IsCompleted)
                .ToList();

            // Pitfall: static call to DateHelper.IsOverdue — no abstraction
            return tasks.Count(t => DateHelper.IsOverdue(t.DueDate));
        }
    }
}
