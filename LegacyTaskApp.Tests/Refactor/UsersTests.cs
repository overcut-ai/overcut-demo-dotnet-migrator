using System;
using LegacyTaskApp.Data.Context;
using LegacyTaskApp.Data.Modern.Users;
using LegacyTaskApp.Data.Services;
using LegacyTaskApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace LegacyTaskApp.Tests.Refactor
{
    public class UsersTests
    {
        private static DbContextOptions<AppDbContext> CreateOptions()
        {
            return new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
        }

        private static AppDbContext CreateContext()
        {
            return new AppDbContext(CreateOptions());
        }

        private static IUsersService CreateService(AppDbContext context)
        {
            return new UsersService(context);
        }

        [Fact]
        public void TaskManagerService_GetUser_DelegatesToUsersService()
        {
            using var context = CreateContext();
            var usersService = new Mock<IUsersService>();
            var expected = new AppUser { Id = "user-1" };
            usersService.Setup(service => service.GetUser("user-1")).Returns(expected);
            var service = new TaskManagerService(context, null, usersService.Object);

            var result = service.GetUser("user-1");

            Assert.Same(expected, result);
            usersService.Verify(mock => mock.GetUser("user-1"), Times.Once);
        }

        [Fact]
        public void TaskManagerService_UpdateUserDisplayName_DelegatesToUsersService()
        {
            using var context = CreateContext();
            var usersService = new Mock<IUsersService>();
            var service = new TaskManagerService(context, null, usersService.Object);

            service.UpdateUserDisplayName("user-1", "New Name");

            usersService.Verify(mock => mock.UpdateUserDisplayName("user-1", "New Name"), Times.Once);
        }

        [Fact]
        public void TaskManagerService_DeactivateUser_DelegatesToUsersService()
        {
            using var context = CreateContext();
            var usersService = new Mock<IUsersService>();
            var service = new TaskManagerService(context, null, usersService.Object);

            service.DeactivateUser("user-1");

            usersService.Verify(mock => mock.DeactivateUser("user-1"), Times.Once);
        }

        [Fact]
        public void TaskManagerService_ValidateUser_DelegatesToUsersService()
        {
            using var context = CreateContext();
            var usersService = new Mock<IUsersService>();
            var user = new AppUser { Id = "user-1" };
            usersService.Setup(mock => mock.ValidateUser(user)).Returns(true);
            var service = new TaskManagerService(context, null, usersService.Object);

            var result = service.ValidateUser(user);

            Assert.True(result);
            usersService.Verify(mock => mock.ValidateUser(user), Times.Once);
        }

        [Fact]
        public void GetUser_WithExistingUser_ReturnsMatchingUser()
        {
            using var context = CreateContext();
            var service = CreateService(context);

            var user = new AppUser { Id = "user-1", UserName = "alice", Email = "alice@example.com", DisplayName = "Alice" };
            context.Users.Add(user);
            context.SaveChanges();

            var result = service.GetUser("user-1");

            Assert.NotNull(result);
            Assert.Equal("user-1", result.Id);
            Assert.Equal("alice", result.UserName);
            Assert.Equal("alice@example.com", result.Email);
            Assert.Equal("Alice", result.DisplayName);
        }

        [Fact]
        public void GetUser_WithMissingUser_ReturnsNull()
        {
            using var context = CreateContext();
            var service = CreateService(context);

            var result = service.GetUser("missing");

            Assert.Null(result);
        }

        [Fact]
        public void GetUser_WithNullUserId_ReturnsNull()
        {
            using var context = CreateContext();
            var service = CreateService(context);

            Assert.Null(service.GetUser(null));
        }

        [Fact]
        public void GetUser_WithEmptyUserId_ReturnsNull()
        {
            using var context = CreateContext();
            var service = CreateService(context);

            Assert.Null(service.GetUser(""));
        }

        [Fact]
        public void UpdateUserDisplayName_WithExistingUser_UpdatesDisplayName()
        {
            var options = CreateOptions();
            using (var context = new AppDbContext(options))
            {
                var service = CreateService(context);
                context.Users.Add(new AppUser { Id = "user-1", UserName = "alice", Email = "alice@example.com", DisplayName = "Old Name" });
                context.SaveChanges();

                service.UpdateUserDisplayName("user-1", "New Name");
            }

            using var verificationContext = new AppDbContext(options);
            var updated = verificationContext.Users.Find("user-1");
            Assert.NotNull(updated);
            Assert.Equal("New Name", updated.DisplayName);
        }

        [Fact]
        public void UpdateUserDisplayName_WithNullName_StoresNullDisplayName()
        {
            using var context = CreateContext();
            var service = CreateService(context);

            context.Users.Add(new AppUser { Id = "user-1", UserName = "alice", Email = "alice@example.com", DisplayName = "Old Name" });
            context.SaveChanges();

            service.UpdateUserDisplayName("user-1", null);

            Assert.Null(service.GetUser("user-1").DisplayName);
        }

        [Fact]
        public void UpdateUserDisplayName_WithEmptyName_StoresEmptyDisplayName()
        {
            using var context = CreateContext();
            var service = CreateService(context);

            context.Users.Add(new AppUser { Id = "user-1", UserName = "alice", Email = "alice@example.com", DisplayName = "Old Name" });
            context.SaveChanges();

            service.UpdateUserDisplayName("user-1", "");

            Assert.Equal("", service.GetUser("user-1").DisplayName);
        }

        [Fact]
        public void UpdateUserDisplayName_WithMissingUser_DoesNotCreateUserOrThrow()
        {
            using var context = CreateContext();
            var service = CreateService(context);

            service.UpdateUserDisplayName("missing", "New Name");

            Assert.Null(service.GetUser("missing"));
            Assert.Empty(context.Users);
        }

        [Fact]
        public void DeactivateUser_WithExistingUser_SetsLockoutFlags()
        {
            var options = CreateOptions();
            using (var context = new AppDbContext(options))
            {
                var service = CreateService(context);
                context.Users.Add(new AppUser { Id = "user-1", UserName = "alice", Email = "alice@example.com", DisplayName = "Alice", LockoutEnabled = false, LockoutEnd = null });
                context.SaveChanges();

                service.DeactivateUser("user-1");
            }

            using var verificationContext = new AppDbContext(options);
            var updated = verificationContext.Users.Find("user-1");
            Assert.NotNull(updated);
            Assert.True(updated.LockoutEnabled);
            Assert.Equal(DateTimeOffset.MaxValue, updated.LockoutEnd);
        }

        [Fact]
        public void DeactivateUser_WithMissingUser_DoesNothing()
        {
            using var context = CreateContext();
            var service = CreateService(context);

            service.DeactivateUser("missing");

            Assert.Empty(context.Users);
        }

        [Fact]
        public void ValidateUser_WithValidUser_ReturnsTrue()
        {
            var service = CreateService(CreateContext());
            Assert.True(service.ValidateUser(new AppUser { Email = "alice@example.com", UserName = "alice" }));
        }

        [Theory]
        [InlineData(null, "alice")]
        [InlineData("", "alice")]
        [InlineData("   ", "alice")]
        [InlineData("alice@example.com", null)]
        [InlineData("alice@example.com", "")]
        [InlineData("alice@example.com", "   ")]
        public void ValidateUser_WithMissingOrWhitespaceFields_ReturnsFalse(string email, string userName)
        {
            var service = CreateService(CreateContext());
            Assert.False(service.ValidateUser(new AppUser { Email = email, UserName = userName }));
        }

        [Fact]
        public void ValidateUser_WithNullUser_ReturnsFalse()
        {
            var service = CreateService(CreateContext());
            Assert.False(service.ValidateUser(null));
        }
    }
}
