using LegacyTaskApp.Domain.Entities;

namespace LegacyTaskApp.Data.Modern.Users
{
    public interface IUsersService
    {
        AppUser GetUser(string userId);
        void UpdateUserDisplayName(string userId, string name);
        void DeactivateUser(string userId);
        bool ValidateUser(AppUser user);
    }
}
