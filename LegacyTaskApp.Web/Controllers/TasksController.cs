using System;
using System.Security.Claims;
using LegacyTaskApp.Data.Services;
using LegacyTaskApp.Domain.Entities;
using LegacyTaskApp.Domain.Enums;
using LegacyTaskApp.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LegacyTaskApp.Web.Controllers
{
    // Req 17.1: Controller requires authenticated users
    [Authorize]
    public class TasksController : Controller
    {
        // Req 17.2: Constructor injection of TaskManagerService (concrete type — no interface)
        private readonly TaskManagerService _taskService;

        public TasksController(TaskManagerService taskService)
        {
            _taskService = taskService;
        }

        // ── Index ──────────────────────────────────────────────────────────────────────

        // Req 17.5: Filter tasks by the authenticated user's ID
        public IActionResult Index()
        {
            var ownerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var tasks   = _taskService.GetAllTasks(ownerId);
            return View(tasks);
        }

        // ── Details ────────────────────────────────────────────────────────────────────

        public IActionResult Details(int id)
        {
            var ownerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var task    = _taskService.GetTaskById(id);

            if (task == null || task.OwnerId != ownerId)
                return NotFound();

            return View(task);
        }

        // ── Create GET ─────────────────────────────────────────────────────────────────

        public IActionResult Create()
        {
            return View();
        }

        // ── Create POST ────────────────────────────────────────────────────────────────

        // Req 17.3: POST Create validates model; empty title returns view with validation error
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(string title, string description,
            DateTime? dueDate, Priority priority)
        {
            // Req 17.3: empty title triggers a validation error — return the view
            if (string.IsNullOrWhiteSpace(title))
            {
                ModelState.AddModelError(nameof(title), "Title is required.");
                return View();
            }

            if (!ModelState.IsValid)
                return View();

            var ownerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            _taskService.CreateTask(title, description, dueDate, priority, ownerId);

            // Req 17.6: Redirect to Index after successful Create
            return RedirectToAction(nameof(Index));
        }

        // ── Edit GET ───────────────────────────────────────────────────────────────────

        public IActionResult Edit(int id)
        {
            var ownerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var task    = _taskService.GetTaskById(id);

            if (task == null || task.OwnerId != ownerId)
                return NotFound();

            return View(task);
        }

        // ── Edit POST ──────────────────────────────────────────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, string name, string description,
            DateTime? dueDate, Priority priority, bool isCompleted)
        {
            var ownerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var task    = _taskService.GetTaskById(id);

            if (task == null || task.OwnerId != ownerId)
                return NotFound();

            if (!ModelState.IsValid)
                return View(task);

            task.Name        = name;
            task.Description = description;
            task.DueDate     = dueDate;
            task.Priority    = priority;
            task.IsCompleted = isCompleted;

            _taskService.UpdateTask(task);

            // Req 17.6: Redirect to Index after successful Edit
            return RedirectToAction(nameof(Index));
        }

        // ── Delete GET ─────────────────────────────────────────────────────────────────

        public IActionResult Delete(int id)
        {
            var ownerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var task    = _taskService.GetTaskById(id);

            if (task == null || task.OwnerId != ownerId)
                return NotFound();

            return View(task);
        }

        // ── DeleteConfirmed POST ───────────────────────────────────────────────────────

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            var ownerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var task    = _taskService.GetTaskById(id);

            if (task == null || task.OwnerId != ownerId)
                return NotFound();

            _taskService.DeleteTask(id);

            // Req 17.6: Redirect to Index after successful Delete
            return RedirectToAction(nameof(Index));
        }

        // ── ExportCsv ──────────────────────────────────────────────────────────────────

        // Req 12.3 / Pitfall: uses ServiceLocator instead of the constructor-injected service
        public IActionResult ExportCsv()
        {
            // Pitfall (Req 12.3): resolves TaskManagerService via ServiceLocator anti-pattern
            // rather than using the _taskService field injected through the constructor.
            var taskService = ServiceLocator.GetService<TaskManagerService>();

            var ownerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var csv     = taskService.ExportTasksToCsv(ownerId);

            return Content(csv, "text/csv");
        }
    }
}
