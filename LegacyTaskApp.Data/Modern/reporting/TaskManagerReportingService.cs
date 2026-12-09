using System;
using System.Linq;
using System.Text;
using LegacyTaskApp.Data.Context;
using LegacyTaskApp.Domain.Entities;
using LegacyTaskApp.Domain.Services;

namespace LegacyTaskApp.Data.Modern.Reporting
{
    public class TaskManagerReportingService : ITaskManagerReportingService
    {
        private readonly AppDbContext _context;

        public TaskManagerReportingService(AppDbContext context)
        {
            _context = context;
        }

        public string ExportTasksToCsv(string ownerId)
        {
            var tasks = _context.TaskItems
                .Where(t => t.OwnerId == ownerId)
                .ToList();
            var sb = new StringBuilder();

            sb.AppendLine("Id,Title,Description,DueDate,Priority,IsCompleted,CreatedAt");

            foreach (var task in tasks)
                sb.AppendLine(BuildCsvRow(task));

            return sb.ToString();
        }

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

            return tasks.Count(t => DateHelper.IsOverdue(t.DueDate));
        }

        private string BuildCsvRow(TaskItem task)
        {
            var dueDate = task.DueDate.HasValue ? task.DueDate.Value.ToString("yyyy-MM-dd") : "";
            var description = (task.Description ?? "").Replace(",", ";").Replace("\"", "'");
            var title = (task.Title ?? "").Replace(",", ";").Replace("\"", "'");

            return $"{task.Id},{title},{description},{dueDate},{task.Priority},{task.IsCompleted},{task.CreatedAt:yyyy-MM-dd}";
        }
    }
}
