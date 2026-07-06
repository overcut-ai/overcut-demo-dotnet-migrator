using LegacyTaskApp.Data.Context;
using LegacyTaskApp.Domain.Entities;

namespace LegacyTaskApp.Data.Repositories
{
    public class TaskRepository
    {
        private readonly AppDbContext _context;

        public TaskRepository(AppDbContext context)
        {
            _context = context;
        }

        public IEnumerable<TaskItem> GetByOwner(string ownerId) =>
            _context.TaskItems.Where(t => t.OwnerId == ownerId).ToList();

        public TaskItem? GetById(int id) =>
            _context.TaskItems.FirstOrDefault(t => t.Id == id);

        public void Add(TaskItem task) { _context.TaskItems.Add(task); _context.SaveChanges(); }
        public void Update(TaskItem task) { _context.TaskItems.Update(task); _context.SaveChanges(); }
        public void Delete(int id)
        {
            var t = GetById(id);
            if (t != null) { _context.TaskItems.Remove(t); _context.SaveChanges(); }
        }
    }
}
