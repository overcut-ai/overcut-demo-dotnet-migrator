using LegacyTaskApp.Domain.Entities;

namespace LegacyTaskApp.Data.Modern.Validation
{
    public interface ITaskValidationService
    {
        bool ValidateTask(TaskItem task);

        bool ValidateUser(AppUser user);
    }
}
