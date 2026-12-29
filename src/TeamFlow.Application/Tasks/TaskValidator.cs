using TeamFlow.Application.Exceptions;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.Tasks
{
   internal sealed record ValidatedTaskInput(string Title, string? Description, TaskPriority Priority);

   internal static class TaskValidator
   {
      public static ValidatedTaskInput Validate(CreateTaskCommand command, DateOnly today)
      {
         var errors = new Dictionary<string, string[]>();

         // BR-T5. Only for new tasks: an existing task may keep a due date that has passed.
         if (command.DueDate < today)
         {
            errors["DueDate"] = ["Due date cannot be in the past."];
         }

         return Validate(command.Title, command.Description, command.Priority ?? TaskPriority.Medium, errors);
      }

      public static ValidatedTaskInput Validate(UpdateTaskCommand command)
      {
         var errors = new Dictionary<string, string[]>();
         if (command.UpdatedAt is null)
         {
            errors["UpdatedAt"] = ["UpdatedAt is required. Send the value the task had when you loaded it."];
         }

         return Validate(command.Title, command.Description, command.Priority, errors);
      }

      private static ValidatedTaskInput Validate(
         string? title,
         string? description,
         TaskPriority? priority,
         Dictionary<string, string[]> errors)
      {
         var trimmedTitle = title?.Trim();
         if (string.IsNullOrEmpty(trimmedTitle))
         {
            errors["Title"] = ["Title is required."];
         }
         else if (trimmedTitle.Length > TaskItem.TitleMaxLength)
         {
            errors["Title"] = [$"Title cannot exceed {TaskItem.TitleMaxLength} characters."];
         }

         var trimmedDescription = description?.Trim();
         if (trimmedDescription?.Length > TaskItem.DescriptionMaxLength)
         {
            errors["Description"] = [$"Description cannot exceed {TaskItem.DescriptionMaxLength} characters."];
         }

         if (priority is null)
         {
            errors["Priority"] = ["Priority is required."];
         }
         else if (!Enum.IsDefined(priority.Value))
         {
            errors["Priority"] = ["Priority is not a valid task priority."];
         }

         if (errors.Count > 0)
         {
            throw new FieldValidationException(errors);
         }

         return new ValidatedTaskInput(trimmedTitle!, trimmedDescription, priority!.Value);
      }
   }
}
