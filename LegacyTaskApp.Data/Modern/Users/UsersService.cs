using System;
using System.Linq;
using LegacyTaskApp.Data.Context;
using LegacyTaskApp.Domain.Entities;

namespace LegacyTaskApp.Data.Modern.Users
{
    public class UsersService : IUsersService
    {
        private readonly AppDbContext _context;

        public UsersService(AppDbContext context)
        {
            _context = context;
        }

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
                user.LockoutEnabled = true;
                user.LockoutEnd = DateTimeOffset.MaxValue;
                _context.Users.Update(user);
                _context.SaveChanges();
            }
        }

        public bool ValidateUser(AppUser user)
        {
            return user != null &&
                   !string.IsNullOrWhiteSpace(user.Email) &&
                   !string.IsNullOrWhiteSpace(user.UserName);
        }
    }
}
