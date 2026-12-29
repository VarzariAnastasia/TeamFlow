using TeamFlow.Application.Exceptions;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.Projects
{
   internal sealed record ValidatedProjectInput(string Name, string? Description, DateTime StartDate, DateTime? EndDate, ProjectStatus Status);

   internal static class ProjectValidator
   {
      public static ValidatedProjectInput Validate(CreateProjectCommand command)
         => Validate(command.Name, command.Description, command.StartDate, command.EndDate, ProjectStatus.Planned);

      public static ValidatedProjectInput Validate(UpdateProjectCommand command)
         => Validate(command.Name, command.Description, command.StartDate, command.EndDate, command.Status);

      private static ValidatedProjectInput Validate(
         string? name,
         string? description,
         DateTime? startDate,
         DateTime? endDate,
         ProjectStatus? status)
      {
         // Each field has at most one error, so a plain dictionary is enough.
         var errors = new Dictionary<string, string[]>();

         var trimmedName = name?.Trim();
         if (string.IsNullOrEmpty(trimmedName))
         {
            errors["Name"] = ["Name is required."];
         }
         else if (trimmedName.Length > Project.NameMaxLength)
         {
            errors["Name"] = [$"Name cannot exceed {Project.NameMaxLength} characters."];
         }

         var trimmedDescription = description?.Trim();
         if (trimmedDescription?.Length > Project.DescriptionMaxLength)
         {
            errors["Description"] = [$"Description cannot exceed {Project.DescriptionMaxLength} characters."];
         }

         if (startDate is null)
         {
            errors["StartDate"] = ["Start date is required."];
         }
         else if (endDate < startDate)
         {
            errors["EndDate"] = ["End date cannot be earlier than start date."];
         }

         if (status is null)
         {
            errors["Status"] = ["Status is required."];
         }
         else if (!Enum.IsDefined(status.Value))
         {
            errors["Status"] = ["Status is not a valid project status."];
         }

         if (errors.Count > 0)
         {
            throw new FieldValidationException(errors);
         }

         return new ValidatedProjectInput(trimmedName!, trimmedDescription, startDate!.Value, endDate, status!.Value);
      }
   }
}
