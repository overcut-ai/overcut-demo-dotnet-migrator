using System.Linq;
using System.Security.Claims;
using LegacyTaskApp.Data.Services;
using LegacyTaskApp.Domain.Entities;
using LegacyTaskApp.Domain.Models;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace LegacyTaskApp.Web.Controllers
{
    // Pitfall (Req 24.1): [ApiController] makes ModelState.IsValid checks redundant,
    // but they are manually added anyway — legacy 3.1 pattern before [ApiController]
    // auto-validation was widely understood.
    [ApiController]
    [Route("api/[controller]")]
    public class TaskApiController : ControllerBase
    {
        private readonly TaskManagerService _taskService;

        public TaskApiController(TaskManagerService taskService)
        {
            _taskService = taskService;
        }

        // Pitfall (Req 24.2): returns IActionResult instead of ActionResult<T>.
        // In .NET 3.1 this was common; .NET 8 prefers ActionResult<T> for OpenAPI
        // schema generation. Also includes a ModelState.IsValid check on a GET
        // action — completely redundant since GETs have no request body to validate.
        [HttpGet]
        public IActionResult GetAll()
        {
            // Pitfall (Req 24.1): manual ModelState check on a GET — extra pitfall,
            // [ApiController] already handles this and there is no body to bind.
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var tasks = _taskService.GetAllTasks(userId);
            return Ok(tasks);
        }

        // Pitfall (Req 24.2): IActionResult instead of ActionResult<TaskItem>.
        // [FromRoute] worked in 3.1; in .NET 8 route binding inference means the
        // attribute is often redundant, but its presence here is a signal for the
        // migration agent.
        [HttpGet("{id}")]
        public IActionResult GetById([FromRoute] int id)
        {
            var task = _taskService.GetTaskById(id);
            if (task == null)
                return NotFound();

            return Ok(task);
        }

        // Pitfall (Req 24.1, 24.2): IActionResult return type + manual ModelState
        // check. With [ApiController] the framework already returns a 400 with
        // validation errors before the action body executes — this check is dead code
        // in practice, but it was the standard .NET 3.1 idiom and the migration agent
        // must recognise it as redundant.
        [HttpPost]
        public IActionResult Create([FromBody] TaskItem task)
        {
            // Pitfall (Req 24.1): redundant manual ModelState.IsValid check.
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var created = _taskService.CreateTask(
                task.Name,
                task.Description,
                task.DueDate,
                task.Priority,
                userId);

            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        // Pitfall (Req 24.5, 7.3): manual JSON serialization via JsonConvert.SerializeObject
        // (Newtonsoft.Json) and Content() instead of simply returning Ok(taskSummaries).
        // In .NET 8 the default serializer is System.Text.Json; using Newtonsoft here
        // creates a dual-serializer inconsistency the migration agent must resolve.
        [HttpGet("summary")]
        public IActionResult GetSummary()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var tasks = _taskService.GetAllTasks(userId);

            // Build summary models — Newtonsoft.Json attributes on TaskSummaryModel
            // (e.g. [JsonProperty("task_id")]) are honoured here but would be silently
            // ignored if the migration agent switches to STJ without adding a custom
            // naming policy (Req 7.2).
            var taskSummaries = tasks.Select(t => new TaskSummaryModel
            {
                Id       = t.Id,
                Title    = t.Name,
                Priority = t.Priority,
                DueDate  = t.DueDate
            }).ToList();

            // Pitfall (Req 24.5): explicit Newtonsoft serialization + Content() call
            // instead of the idiomatic Ok(taskSummaries).
            var json = JsonConvert.SerializeObject(taskSummaries);
            return Content(json, "application/json");
        }

        // Pitfall (Req 24.3): mixing [FromRoute], [FromBody], and [FromQuery] in a single
        // action signature. This combination worked without ambiguity in ASP.NET Core 3.1,
        // but in .NET 8 the default binding inference rules differ and can cause issues
        // when an agent naively removes the explicit binding attributes.
        // Pitfall (Req 24.1): another manual ModelState.IsValid check on a PUT.
        [HttpPut("{id}")]
        public IActionResult Update([FromRoute] int id, [FromBody] TaskItem task, [FromQuery] bool force)
        {
            // Pitfall (Req 24.1): redundant manual ModelState.IsValid check.
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var existing = _taskService.GetTaskById(id);
            if (existing == null)
                return NotFound();

            // Pitfall: `force` query param is accepted but its semantics are ambiguous —
            // legacy code often added flags like this without clear documentation.
            // The migration agent must decide whether to preserve or refactor this.
            if (!force && existing.IsCompleted)
            {
                return BadRequest("Cannot update a completed task without force=true.");
            }

            existing.Name        = task.Name;
            existing.Description = task.Description;
            existing.DueDate     = task.DueDate;
            existing.Priority    = task.Priority;
            existing.IsCompleted = task.IsCompleted;

            _taskService.UpdateTask(existing);
            return Ok(existing);
        }
    }
}
