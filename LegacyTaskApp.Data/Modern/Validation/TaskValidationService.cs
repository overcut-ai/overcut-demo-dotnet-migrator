using LegacyTaskApp.Domain.Entities;
using LegacyTaskApp.Domain.Services;

namespace LegacyTaskApp.Data.Modern.Validation
{
    public class TaskValidationService : ITaskValidationService
    {
        public bool ValidateTask(TaskItem task)
        {
            return TaskValidator.ValidateTitle(task.Name) &&
                   TaskValidator.ValidateDueDate(task.DueDate) &&
                   TaskValidator.ValidatePriority((int)task.Priority);
        }

        public bool ValidateUser(AppUser user)
        {
            return user != null &&
                   !string.IsNullOrWhiteSpace(user.Email) &&
                   !string.IsNullOrWhiteSpace(user.UserName);
        }
    }
}
