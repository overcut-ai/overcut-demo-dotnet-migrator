using System;
using LegacyTaskApp.Data.Context;
using LegacyTaskApp.Data.Modern.Validation;
using LegacyTaskApp.Data.Services;
using LegacyTaskApp.Domain.Entities;
using LegacyTaskApp.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LegacyTaskApp.Tests.Refactor
{
    public class ValidationTests
    {
        private static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }

        private static TaskManagerService CreateService()
        {
            return new TaskManagerService(CreateContext(), null);
        }

        [Fact]
        public void Constructor_WithNullValidationService_ThrowsArgumentNullException()
        {
            using var context = CreateContext();

            var exception = Assert.Throws<ArgumentNullException>(
                () => new TaskManagerService(context, null, null));

            Assert.Equal("validationService", exception.ParamName);
        }

        [Fact]
        public void ValidateTask_WithInjectedValidationService_ForwardsTaskAndReturnsResult()
        {
            using var context = CreateContext();
            var validationService = new FakeTaskValidationService { TaskResult = false };
            var service = new TaskManagerService(context, null, validationService);
            var task = new TaskItem();

            var result = service.ValidateTask(task);

            Assert.False(result);
            Assert.Same(task, validationService.ReceivedTask);
        }

        [Fact]
        public void ValidateUser_WithInjectedValidationService_ForwardsUserAndReturnsResult()
        {
            using var context = CreateContext();
            var validationService = new FakeTaskValidationService { UserResult = true };
            var service = new TaskManagerService(context, null, validationService);
            var user = new AppUser();

            var result = service.ValidateUser(user);

            Assert.True(result);
            Assert.Same(user, validationService.ReceivedUser);
        }

        [Fact]
        public void ValidateTask_WithValidTask_ReturnsTrue()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);
            var task = new TaskItem
            {
                Name = "Valid task",
                DueDate = DateTime.UtcNow.AddDays(2),
                Priority = Priority.Medium
            };

            var result = service.ValidateTask(task);

            Assert.True(result);
        }

        [Fact]
        public void ValidateTask_WithNullName_ReturnsFalse()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);
            var task = new TaskItem
            {
                Name = null,
                DueDate = DateTime.UtcNow.AddDays(2),
                Priority = Priority.Low
            };

            var result = service.ValidateTask(task);

            Assert.False(result);
        }

        [Fact]
        public void ValidateTask_WithEmptyName_ReturnsFalse()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);
            var task = new TaskItem
            {
                Name = string.Empty,
                DueDate = DateTime.UtcNow.AddDays(2),
                Priority = Priority.Low
            };

            var result = service.ValidateTask(task);

            Assert.False(result);
        }

        [Fact]
        public void ValidateTask_WithWhitespaceName_ReturnsFalse()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);
            var task = new TaskItem
            {
                Name = "   ",
                DueDate = DateTime.UtcNow.AddDays(2),
                Priority = Priority.Low
            };

            var result = service.ValidateTask(task);

            Assert.False(result);
        }

        [Fact]
        public void ValidateTask_WithTooLongName_ReturnsFalse()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);
            var task = new TaskItem
            {
                Name = new string('a', 201),
                DueDate = DateTime.UtcNow.AddDays(2),
                Priority = Priority.Low
            };

            var result = service.ValidateTask(task);

            Assert.False(result);
        }

        [Fact]
        public void ValidateTask_WithNullDueDate_ReturnsTrue()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);
            var task = new TaskItem
            {
                Name = "Valid task",
                DueDate = null,
                Priority = Priority.Low
            };

            var result = service.ValidateTask(task);

            Assert.True(result);
        }

        [Fact]
        public void ValidateTask_WithFutureDueDate_ReturnsTrue()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);
            var task = new TaskItem
            {
                Name = "Valid task",
                DueDate = DateTime.UtcNow.AddMinutes(2),
                Priority = Priority.Low
            };

            var result = service.ValidateTask(task);

            Assert.True(result);
        }

        [Fact]
        public void ValidateTask_WithPastDueDate_ReturnsFalse()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);
            var task = new TaskItem
            {
                Name = "Valid task",
                DueDate = DateTime.UtcNow.AddMinutes(-2),
                Priority = Priority.Low
            };

            var result = service.ValidateTask(task);

            Assert.False(result);
        }

        [Fact]
        public void ValidateTask_WithRecentPastDueDate_ReturnsTrue()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);
            var task = new TaskItem
            {
                Name = "Valid task",
                DueDate = DateTime.UtcNow.AddSeconds(-30),
                Priority = Priority.Low
            };

            var result = service.ValidateTask(task);

            Assert.True(result);
        }

        [Fact]
        public void ValidateTask_WithDefinedPriorityValues_ReturnsTrue()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);
            var low = new TaskItem { Name = "Task", DueDate = DateTime.UtcNow.AddDays(1), Priority = Priority.Low };
            var medium = new TaskItem { Name = "Task", DueDate = DateTime.UtcNow.AddDays(1), Priority = Priority.Medium };
            var high = new TaskItem { Name = "Task", DueDate = DateTime.UtcNow.AddDays(1), Priority = Priority.High };

            Assert.True(service.ValidateTask(low));
            Assert.True(service.ValidateTask(medium));
            Assert.True(service.ValidateTask(high));
        }

        [Fact]
        public void ValidateTask_WithUndefinedPriorityValue_ReturnsFalse()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);
            var task = new TaskItem
            {
                Name = "Valid task",
                DueDate = DateTime.UtcNow.AddDays(1),
                Priority = (Priority)999
            };

            var result = service.ValidateTask(task);

            Assert.False(result);
        }

        [Fact]
        public void ValidateTask_WithNullTask_ThrowsNullReferenceException()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);

            Assert.Throws<NullReferenceException>(() => service.ValidateTask(null));
        }

        [Fact]
        public void ValidateUser_WithValidUser_ReturnsTrue()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);
            var user = new AppUser
            {
                Email = "user@example.com",
                UserName = "user1"
            };

            var result = service.ValidateUser(user);

            Assert.True(result);
        }

        [Fact]
        public void ValidateUser_WithNull_ReturnsFalse()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);

            var result = service.ValidateUser(null);

            Assert.False(result);
        }

        [Fact]
        public void ValidateUser_WithNullEmail_ReturnsFalse()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);
            var user = new AppUser
            {
                Email = null,
                UserName = "user1"
            };

            var result = service.ValidateUser(user);

            Assert.False(result);
        }

        [Fact]
        public void ValidateUser_WithEmptyEmail_ReturnsFalse()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);
            var user = new AppUser
            {
                Email = string.Empty,
                UserName = "user1"
            };

            var result = service.ValidateUser(user);

            Assert.False(result);
        }

        [Fact]
        public void ValidateUser_WithWhitespaceEmail_ReturnsFalse()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);
            var user = new AppUser
            {
                Email = "   ",
                UserName = "user1"
            };

            var result = service.ValidateUser(user);

            Assert.False(result);
        }

        [Fact]
        public void ValidateUser_WithNullUserName_ReturnsFalse()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);
            var user = new AppUser
            {
                Email = "user@example.com",
                UserName = null
            };

            var result = service.ValidateUser(user);

            Assert.False(result);
        }

        [Fact]
        public void ValidateUser_WithEmptyUserName_ReturnsFalse()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);
            var user = new AppUser
            {
                Email = "user@example.com",
                UserName = string.Empty
            };

            var result = service.ValidateUser(user);

            Assert.False(result);
        }

        [Fact]
        public void ValidateUser_WithWhitespaceUserName_ReturnsFalse()
        {
            using var context = CreateContext();
            var service = new TaskManagerService(context, null);
            var user = new AppUser
            {
                Email = "user@example.com",
                UserName = "   "
            };

            var result = service.ValidateUser(user);

            Assert.False(result);
        }

        private sealed class FakeTaskValidationService : ITaskValidationService
        {
            public bool TaskResult { get; set; }

            public bool UserResult { get; set; }

            public TaskItem ReceivedTask { get; private set; }

            public AppUser ReceivedUser { get; private set; }

            public bool ValidateTask(TaskItem task)
            {
                ReceivedTask = task;
                return TaskResult;
            }

            public bool ValidateUser(AppUser user)
            {
                ReceivedUser = user;
                return UserResult;
            }
        }
    }
}
