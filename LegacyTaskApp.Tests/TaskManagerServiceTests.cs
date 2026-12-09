using System;
using System.Linq;
using LegacyTaskApp.Data.Context;
using LegacyTaskApp.Data.Modern.Users;
using LegacyTaskApp.Data.Services;
using LegacyTaskApp.Domain.Entities;
using LegacyTaskApp.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LegacyTaskApp.Tests
{
    // Req 22.1 — at least 10 test methods covering TaskManagerService
    // Req 22.4 — no interface mocking; concrete classes instantiated with all dependencies
    // Req 22.5 — at least 2 brittle tests that require setting up unrelated state
    public class TaskManagerServiceTests
    {
        // ── Helpers ───────────────────────────────────────────────────────────────────

        /// <summary>
        /// Creates a fresh InMemory AppDbContext with a unique database name so every
        /// test is fully isolated from every other test's EF change tracker state.
        /// </summary>
        private static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            return new AppDbContext(options);
        }

        /// <summary>
        /// Constructs a TaskManagerService with the given AppDbContext and null for
        /// MongoDbContext, since none of the tested methods reach MongoDB.
        /// (Req 22.4) — Passes null because MongoDbContext requires IConfiguration and
        /// there is no interface to mock; none of the 10 tested methods use _mongoContext.
        /// </summary>
        private static TaskManagerService CreateService(AppDbContext context)
        {
            // MongoDbContext is intentionally null — its constructor requires IConfiguration
            // and no tested method in this suite invokes it.
            return new TaskManagerService(context, null, new UsersService(context));
        }

        // ── 1. CreateTask_WithValidData_PersistsToDatabase ────────────────────────────

        [Fact]
        public void CreateTask_WithValidData_PersistsToDatabase()
        {
            using var context = CreateContext();
            var svc = CreateService(context);

            var task = svc.CreateTask("Buy groceries", "Milk and eggs",
                DateTime.UtcNow.AddDays(2), Priority.Low, "user-1");

            Assert.NotNull(task);
            Assert.True(task.Id > 0);
            Assert.Equal("Buy groceries", task.Name);
            Assert.Equal("user-1", task.OwnerId);
            Assert.False(task.IsCompleted);
            // Verify it was actually persisted to the InMemory store
            Assert.Single(context.TaskItems);
        }

        // ── 2. CreateTask_WithEmptyTitle_PersistsTaskWithEmptyName ───────────────────
        // TaskManagerService has no guard for empty/null titles — it stores whatever
        // is passed in (the God class omits input validation in the Create path).

        [Fact]
        public void CreateTask_WithEmptyTitle_PersistsTaskWithEmptyName()
        {
            using var context = CreateContext();
            var svc = CreateService(context);

            // The God class does not validate the title in CreateTask; it simply stores it.
            var task = svc.CreateTask("", "desc", null, Priority.Low, "user-1");

            Assert.NotNull(task);
            Assert.Equal("", task.Name);
            Assert.Single(context.TaskItems);
        }

        // ── 3. GetAllTasks_ReturnsOnlyOwnerTasks ─────────────────────────────────────

        [Fact]
        public void GetAllTasks_ReturnsOnlyOwnerTasks()
        {
            using var context = CreateContext();
            var svc = CreateService(context);

            svc.CreateTask("Alice task 1", null, null, Priority.Low,    "alice");
            svc.CreateTask("Alice task 2", null, null, Priority.Medium, "alice");
            svc.CreateTask("Bob task",     null, null, Priority.High,   "bob");

            var aliceTasks = svc.GetAllTasks("alice").ToList();

            Assert.Equal(2, aliceTasks.Count);
            Assert.All(aliceTasks, t => Assert.Equal("alice", t.OwnerId));
        }

        // ── 4. GetTaskById_ReturnsCorrectTask ─────────────────────────────────────────

        [Fact]
        public void GetTaskById_ReturnsCorrectTask()
        {
            using var context = CreateContext();
            var svc = CreateService(context);

            var created = svc.CreateTask("Find me", null, null, Priority.Low, "user-1");

            var found = svc.GetTaskById(created.Id);

            Assert.NotNull(found);
            Assert.Equal(created.Id, found.Id);
            Assert.Equal("Find me", found.Name);
        }

        // ── 5. UpdateTask_ChangesFields ───────────────────────────────────────────────

        [Fact]
        public void UpdateTask_ChangesFields()
        {
            using var context = CreateContext();
            var svc = CreateService(context);

            var task = svc.CreateTask("Original title", null, null, Priority.Low, "user-1");

            task.Name        = "Updated title";
            task.IsCompleted = true;
            task.Priority    = Priority.High;
            svc.UpdateTask(task);

            var reloaded = svc.GetTaskById(task.Id);
            Assert.Equal("Updated title", reloaded.Name);
            Assert.True(reloaded.IsCompleted);
            Assert.Equal(Priority.High, reloaded.Priority);
        }

        // ── 6. DeleteTask_RemovesFromDatabase ─────────────────────────────────────────

        [Fact]
        public void DeleteTask_RemovesFromDatabase()
        {
            using var context = CreateContext();
            var svc = CreateService(context);

            var task = svc.CreateTask("Delete me", null, null, Priority.Low, "user-1");
            Assert.Single(context.TaskItems);

            svc.DeleteTask(task.Id);

            Assert.Empty(context.TaskItems);
            Assert.Null(svc.GetTaskById(task.Id));
        }

        // ── 7. GetCompletionRate_ReturnsCorrectFraction ───────────────────────────────

        [Fact]
        public void GetCompletionRate_ReturnsCorrectFraction()
        {
            using var context = CreateContext();
            var svc = CreateService(context);

            var t1 = svc.CreateTask("Task A", null, null, Priority.Low, "user-1");
            var t2 = svc.CreateTask("Task B", null, null, Priority.Low, "user-1");
            var t3 = svc.CreateTask("Task C", null, null, Priority.Low, "user-1");

            t1.IsCompleted = true;
            svc.UpdateTask(t1);
            t2.IsCompleted = true;
            svc.UpdateTask(t2);
            // t3 remains incomplete

            var rate = svc.GetCompletionRate("user-1");

            Assert.Equal(2.0 / 3.0, rate, precision: 10);
        }

        // ── 8. GetOverdueCount_ReturnsCorrectCount ────────────────────────────────────

        [Fact]
        public void GetOverdueCount_ReturnsCorrectCount()
        {
            using var context = CreateContext();
            var svc = CreateService(context);

            // Two tasks with past due dates → overdue
            svc.CreateTask("Past 1", null, DateTime.UtcNow.AddDays(-5),  Priority.Low, "user-1");
            svc.CreateTask("Past 2", null, DateTime.UtcNow.AddDays(-1),  Priority.Low, "user-1");
            // One task with a future due date → not overdue
            svc.CreateTask("Future", null, DateTime.UtcNow.AddDays(10),  Priority.Low, "user-1");
            // One completed task with a past due date → must not count (filter: !IsCompleted)
            var done = svc.CreateTask("Done past", null, DateTime.UtcNow.AddDays(-3), Priority.Low, "user-1");
            done.IsCompleted = true;
            svc.UpdateTask(done);

            var count = svc.GetOverdueCount("user-1");

            Assert.Equal(2, count);
        }

        // ── 9. ExportTasksToCsv_ReturnsValidCsvString ─────────────────────────────────

        [Fact]
        public void ExportTasksToCsv_ReturnsValidCsvString()
        {
            using var context = CreateContext();
            var svc = CreateService(context);

            svc.CreateTask("Report", "Q4 numbers", DateTime.UtcNow.AddDays(7), Priority.High, "user-1");

            var csv = svc.ExportTasksToCsv("user-1");

            // Must contain the header line
            Assert.Contains("Id,Title,Description,DueDate,Priority,IsCompleted,CreatedAt", csv);
            // Must contain the task title
            Assert.Contains("Report", csv);
            // Must contain the priority value
            Assert.Contains("High", csv);
        }

        // ── 10. FormatDueSoonNotification_ContainsTaskTitle ───────────────────────────

        [Fact]
        public void FormatDueSoonNotification_ContainsTaskTitle()
        {
            using var context = CreateContext();
            var svc = CreateService(context);

            var task = svc.CreateTask("Sprint planning", null,
                DateTime.UtcNow.AddDays(1), Priority.Medium, "user-1");

            var notification = svc.FormatDueSoonNotification(task);

            // The notification must reference the task's Title (which returns task.Name)
            Assert.Contains("Sprint planning", notification);
            // Sanity-check the word "Reminder" is present per the God class template
            Assert.Contains("Reminder", notification);
        }

        // ══════════════════════════════════════════════════════════════════════════════
        // Brittle tests required by Req 22.5 — God class forces unrelated state setup
        // ══════════════════════════════════════════════════════════════════════════════

        // ── 11. [BRITTLE] GetCompletionRate filters by OwnerId ────────────────────────
        //
        // This test exists purely to prove that GetCompletionRate filters by OwnerId.
        // To do so it MUST also create tasks for a *different* owner ("other-user") and
        // mark them all completed — state that is completely unrelated to the assertion.
        // Brittleness: any change to CreateTask or UpdateTask (the unrelated code paths
        // that must be exercised as setup) will break this test, even though neither is
        // what we are actually testing here.

        [Fact]
        public void GetCompletionRate_IgnoresTasksOwnedByOtherUsers_Brittle()
        {
            using var context = CreateContext();
            var svc = CreateService(context);

            // ── Unrelated setup: create tasks for "other-user" and complete them all.
            //    We do not care about other-user's rate; we only need the rows to exist
            //    so we can prove they don't pollute "target-user"'s result.
            var o1 = svc.CreateTask("Other A", null, null, Priority.Low,  "other-user");
            var o2 = svc.CreateTask("Other B", null, null, Priority.High, "other-user");
            o1.IsCompleted = true; svc.UpdateTask(o1);  // ← unrelated to the assertion below
            o2.IsCompleted = true; svc.UpdateTask(o2);  // ← unrelated to the assertion below
            // ── End of unrelated setup ────────────────────────────────────────────────

            // Actual subject: target-user has 2 tasks, only 1 completed → 50 %
            var t1 = svc.CreateTask("Target A", null, null, Priority.Medium, "target-user");
            var t2 = svc.CreateTask("Target B", null, null, Priority.Medium, "target-user");
            t1.IsCompleted = true;
            svc.UpdateTask(t1);

            var rate = svc.GetCompletionRate("target-user");

            // Would be 1.0 if other-user's tasks leaked through (4 out of 4 complete).
            Assert.Equal(0.5, rate, precision: 10);
        }

        // ── 12. [BRITTLE] ExportTasksToCsv reflects IsCompleted state set via UpdateTask
        //
        // This test verifies that the CSV export includes the correct IsCompleted value.
        // To set that value it MUST chain through CreateTask → UpdateTask before calling
        // ExportTasksToCsv — three distinct methods that are each unrelated to the CSV
        // formatting logic that is the actual assertion target.
        // Brittleness: a regression in CreateTask, UpdateTask, *or* the EF SaveChanges
        // path will fail this test even though none of those are what we are testing.

        [Fact]
        public void ExportTasksToCsv_ReflectsIsCompletedStateSetViaUpdateTask_Brittle()
        {
            using var context = CreateContext();
            var svc = CreateService(context);

            // Step 1 (unrelated): create a task via CreateTask
            var task = svc.CreateTask("Finish report", "Annual data",
                DateTime.UtcNow.AddDays(5), Priority.High, "user-csv");

            // Step 2 (unrelated): mark it complete via UpdateTask
            task.IsCompleted = true;
            svc.UpdateTask(task);  // ← unrelated to CSV formatting

            // Step 3 (actual subject under test): export to CSV
            var csv = svc.ExportTasksToCsv("user-csv");

            // The CSV row must reflect the completed state persisted in step 2
            Assert.Contains("True", csv);
            // Title must appear
            Assert.Contains("Finish report", csv);
        }
    }
}
