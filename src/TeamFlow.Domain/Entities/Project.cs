using TeamFlow.Domain.Exceptions;

namespace TeamFlow.Domain.Entities
{
   public class Project
   {
      public const int NameMaxLength = 200;
      public const int DescriptionMaxLength = 4000;
      public Guid Id { get; private set; }
      public string Name { get; private set; }
      public string? Description { get; private set; }
      public DateTime StartDate { get; private set; }
      public DateTime? EndDate { get; private set; }
      public Enums.ProjectStatus Status { get; private set; } = Enums.ProjectStatus.Planned;
      public Guid CreatedByUserId { get; private set; }
      public DateTime CreatedAt { get; private set; }
      public DateTime? UpdatedAt { get; private set; }

      public Project(string name, string? description, DateTime startDate, DateTime? endDate, Guid createdByUserId, DateTime now)
      {
         Id = Guid.NewGuid();

         Name = ValidateName(name);
         Description = ValidateDescription(description);
         StartDate = startDate;
         EndDate = ValidateDates(startDate, endDate);
         CreatedByUserId = createdByUserId;
         CreatedAt = now;
      }

      private string ValidateName(string name)
      {
         var trimmedName = name?.Trim();

         if (string.IsNullOrWhiteSpace(trimmedName))
         {
            throw new BusinessRuleException("Project name cannot be empty.");
         }
         if (trimmedName.Length > NameMaxLength)
         {
            throw new BusinessRuleException($"Project name cannot exceed {NameMaxLength} characters.");
         }
         return trimmedName;
      }

      private string? ValidateDescription(string? description)
      {
         var trimmedDescription = description?.Trim();
         if (trimmedDescription != null && trimmedDescription.Length > DescriptionMaxLength)
         {
            throw new BusinessRuleException($"Project description cannot exceed {DescriptionMaxLength} characters.");
         }
         return string.IsNullOrEmpty(trimmedDescription) ? null : trimmedDescription; 
      }

      private DateTime? ValidateDates(DateTime startDate, DateTime? endDate)
      {
         if (endDate.HasValue && endDate.Value < startDate)
         {
            throw new BusinessRuleException("End date cannot be earlier than start date.");
         }

         return endDate;
      }

      /// <summary>
      /// BR-P14. Done tasks divided by all non-archived tasks, rounded down.
      /// A project with no non-archived tasks is 0%.
      /// </summary>
      public static int CompletionPercentage(int doneTaskCount, int nonArchivedTaskCount)
      {
         if (doneTaskCount < 0 || nonArchivedTaskCount < 0)
         {
            throw new BusinessRuleException("Task counts cannot be negative.");
         }
         if (doneTaskCount > nonArchivedTaskCount)
         {
            throw new BusinessRuleException("Done tasks cannot exceed non-archived tasks.");
         }
         if (nonArchivedTaskCount == 0)
         {
            return 0;
         }

         return (int)((long)doneTaskCount * 100 / nonArchivedTaskCount);
      }

      /// <summary>
      /// BR-P7, BR-P8. Archived projects are read-only and cannot receive new tasks.
      /// </summary>
      public void EnsureMutable()
      {
         if (Status == Enums.ProjectStatus.Archived)
         {
            throw new BusinessRuleException("An archived project is read-only.");
         }
      }

      public void Archive(DateTime now)
      {
         if (Status == Enums.ProjectStatus.Archived)
            return;

         if (Status == Enums.ProjectStatus.Completed)
            Status = Enums.ProjectStatus.Archived;
         else
            throw new BusinessRuleException("Only completed projects can be archived.");

         UpdatedAt = now;
      }

      public void ChangeStatus(Enums.ProjectStatus newStatus, DateTime now)
      {
         EnsureNotArchived();
         if (newStatus == Enums.ProjectStatus.Archived)
         {
            throw new BusinessRuleException("Cannot change status to Archived state. Use Archive instead.");
         }   
        
         Status = newStatus;
         UpdatedAt = now;

      }

      public void Update(string name, string? description, DateTime startDate, DateTime? endDate, DateTime now)
      {
         EnsureNotArchived();

         Name = ValidateName(name);
         Description = ValidateDescription(description);
         StartDate = startDate;
         EndDate = ValidateDates(startDate, endDate);
         UpdatedAt = now;
      }

      private void EnsureNotArchived() => EnsureMutable();
   }
}
