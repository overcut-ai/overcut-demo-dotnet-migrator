using System;
using System.Linq;
using LegacyTaskApp.Data.Context;
using LegacyTaskApp.Data.Services;
using LegacyTaskApp.Domain.Entities;
using LegacyTaskApp.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LegacyTaskApp.Tests.Refactor
{
    public class ReportingTests
    {
        private static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }

        private static TaskManagerService CreateService(AppDbContext context)
        {
            return new TaskManagerService(context, null);
        }

        [Fact]
        public void ExportTasksToCsv_WhenOwnerHasNoTasks_ReturnsHeaderOnly()
        {
            using var context = CreateContext();
            var service = CreateService(context);

            var csv = service.ExportTasksToCsv("missing-owner");

            Assert.Equal("Id,Title,Description,DueDate,Priority,IsCompleted,CreatedAt\n", csv);
        }

        [Fact]
        public void ExportTasksToCsv_WhenOwnerHasOneTask_ReturnsHeaderAndSingleRow()
        {
            using var context = CreateContext();
            var service = CreateService(context);
            context.TaskItems.Add(new TaskItem
            {
                Name = "Alpha",
                Description = "Desc",
                DueDate = new DateTime(2026, 12, 25),
                Priority = Priority.High,
                IsCompleted = true,
                OwnerId = "owner-1",
                CreatedAt = new DateTime(2026, 12, 1)
            });
            context.SaveChanges();

            var csv = service.ExportTasksToCsv("owner-1");

            Assert.Equal(
                "Id,Title,Description,DueDate,Priority,IsCompleted,CreatedAt\n1,Alpha,Desc,2026-12-25,High,True,2026-12-01\n",
                csv);
        }

        [Fact]
        public void ExportTasksToCsv_WhenTaskHasNullDueDate_WritesEmptyDueDateField()
        {
            using var context = CreateContext();
            var service = CreateService(context);
            context.TaskItems.Add(new TaskItem
            {
                Name = "Alpha",
                Description = "Desc",
                DueDate = null,
                Priority = Priority.Low,
                IsCompleted = false,
                OwnerId = "owner-1",
                CreatedAt = new DateTime(2026, 12, 1)
            });
            context.SaveChanges();

            var csv = service.ExportTasksToCsv("owner-1");

            Assert.Equal(
                "Id,Title,Description,DueDate,Priority,IsCompleted,CreatedAt\n1,Alpha,Desc,,Low,False,2026-12-01\n",
                csv);
        }

        [Fact]
        public void ExportTasksToCsv_ReplacesCommasAndQuotesInTitleAndDescription()
        {
            using var context = CreateContext();
            var service = CreateService(context);
            context.TaskItems.Add(new TaskItem
            {
                Name = "A,\"B\"",
                Description = "C,\"D\"",
                DueDate = null,
                Priority = Priority.Medium,
                IsCompleted = false,
                OwnerId = "owner-1",
                CreatedAt = new DateTime(2026, 12, 1)
            });
            context.SaveChanges();

            var csv = service.ExportTasksToCsv("owner-1");

            Assert.Equal(
                "Id,Title,Description,DueDate,Priority,IsCompleted,CreatedAt\n1,A;'B',C;'D',,Medium,False,2026-12-01\n",
                csv);
            // characterization: current behavior
        }

        [Fact]
        public void GetCompletionRate_WhenOwnerHasNoTasks_ReturnsZero()
        {
            using var context = CreateContext();
            var service = CreateService(context);

            var rate = service.GetCompletionRate("owner-1");

            Assert.Equal(0.0, rate, precision: 10);
        }

        [Fact]
        public void GetCompletionRate_WhenOwnerHasMixedCompletion_ReturnsCompletedRatio()
        {
            using var context = CreateContext();
            var service = CreateService(context);
            context.TaskItems.Add(new TaskItem { Name = "A", OwnerId = "owner-1", IsCompleted = true, Priority = Priority.Low, CreatedAt = DateTime.UtcNow });
            context.TaskItems.Add(new TaskItem { Name = "B", OwnerId = "owner-1", IsCompleted = false, Priority = Priority.Low, CreatedAt = DateTime.UtcNow });
            context.TaskItems.Add(new TaskItem { Name = "C", OwnerId = "owner-1", IsCompleted = true, Priority = Priority.Low, CreatedAt = DateTime.UtcNow });
            context.SaveChanges();

            var rate = service.GetCompletionRate("owner-1");

            Assert.Equal(2.0 / 3.0, rate, precision: 10);
        }

        [Fact]
        public void GetCompletionRate_IgnoresTasksFromOtherOwners()
        {
            using var context = CreateContext();
            var service = CreateService(context);
            context.TaskItems.Add(new TaskItem { Name = "A", OwnerId = "other-owner", IsCompleted = true, Priority = Priority.Low, CreatedAt = DateTime.UtcNow });
            context.TaskItems.Add(new TaskItem { Name = "B", OwnerId = "other-owner", IsCompleted = false, Priority = Priority.Low, CreatedAt = DateTime.UtcNow });
            context.TaskItems.Add(new TaskItem { Name = "C", OwnerId = "owner-1", IsCompleted = true, Priority = Priority.Low, CreatedAt = DateTime.UtcNow });
            context.TaskItems.Add(new TaskItem { Name = "D", OwnerId = "owner-1", IsCompleted = false, Priority = Priority.Low, CreatedAt = DateTime.UtcNow });
            context.SaveChanges();

            var rate = service.GetCompletionRate("owner-1");

            Assert.Equal(0.5, rate, precision: 10);
            // characterization: current behavior
        }

        [Fact]
        public void GetOverdueCount_WhenOwnerHasNoTasks_ReturnsZero()
        {
            using var context = CreateContext();
            var service = CreateService(context);

            var count = service.GetOverdueCount("owner-1");

            Assert.Equal(0, count);
        }

        [Fact]
        public void GetOverdueCount_CountsOnlyIncompletePastDueTasks()
        {
            using var context = CreateContext();
            var service = CreateService(context);
            context.TaskItems.Add(new TaskItem { Name = "Past", OwnerId = "owner-1", IsCompleted = false, DueDate = DateTime.UtcNow.AddDays(-1), Priority = Priority.Low, CreatedAt = DateTime.UtcNow });
            context.TaskItems.Add(new TaskItem { Name = "Future", OwnerId = "owner-1", IsCompleted = false, DueDate = DateTime.UtcNow.AddDays(1), Priority = Priority.Low, CreatedAt = DateTime.UtcNow });
            context.TaskItems.Add(new TaskItem { Name = "DonePast", OwnerId = "owner-1", IsCompleted = true, DueDate = DateTime.UtcNow.AddDays(-2), Priority = Priority.Low, CreatedAt = DateTime.UtcNow });
            context.SaveChanges();

            var count = service.GetOverdueCount("owner-1");

            Assert.Equal(1, count);
        }

        [Fact]
        public void GetOverdueCount_TreatsNowAsNotOverdue()
        {
            using var context = CreateContext();
            var service = CreateService(context);
            context.TaskItems.Add(new TaskItem { Name = "Now", OwnerId = "owner-1", IsCompleted = false, DueDate = DateTime.UtcNow, Priority = Priority.Low, CreatedAt = DateTime.UtcNow });
            context.SaveChanges();

            var count = service.GetOverdueCount("owner-1");

            Assert.Equal(0, count);
        }

        [Fact]
        public void GetOverdueCount_IgnoresTasksFromOtherOwners()
        {
            using var context = CreateContext();
            var service = CreateService(context);
            context.TaskItems.Add(new TaskItem { Name = "Past", OwnerId = "other-owner", IsCompleted = false, DueDate = DateTime.UtcNow.AddDays(-1), Priority = Priority.Low, CreatedAt = DateTime.UtcNow });
            context.TaskItems.Add(new TaskItem { Name = "Past", OwnerId = "owner-1", IsCompleted = false, DueDate = DateTime.UtcNow.AddDays(-1), Priority = Priority.Low, CreatedAt = DateTime.UtcNow });
            context.SaveChanges();

            var count = service.GetOverdueCount("owner-1");

            Assert.Equal(1, count);
        }
    }
}
