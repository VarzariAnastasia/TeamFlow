using TeamFlow.Domain.Exceptions;

namespace TeamFlow.Domain.Entities
{
   public class TaskItem
   {
      public const int DescriptionMaxLength = 4000;
      public const int TitleMaxLength = 200;

      public Guid Id { get; private set; }
      public Guid ProjectId { get; private set; }
      public string Title { get; private set; }
      public string? Description { get; private set; }
      public Guid? AssignedToUserId { get; private set; } = null;
      public Guid CreatedByUserId { get; private set; }
      public Enums.TaskItemStatus Status { get; private set; } = Enums.TaskItemStatus.ToDo;
      public Enums.TaskPriority Priority { get; private set; } = Enums.TaskPriority.Medium;
      public DateOnly? DueDate { get; private set; }
      public DateTime CreatedAt { get; private set; }
      public DateTime UpdatedAt { get; private set; }
      public DateTime? CompletedAt { get; private set; }
      public bool IsArchived { get; private set; } = false;

      // Used by EF Core when loading.
      private TaskItem()
      {
         Title = null!;
      }

      /// <summary>
      /// BR-T1, BR-P8. The project is fixed at creation and must not be archived.
      /// </summary>
      public TaskItem(
         Project project,
         string title,
         string? description,
         Guid createdByUserId,
         DateOnly? dueDate,
         DateTime now,
         Enums.TaskPriority priority = Enums.TaskPriority.Medium)
      {
         project.EnsureMutable();

         Id = Guid.NewGuid();
         ProjectId = project.Id;
         Title = ValidateTitle(title);
         Description = ValidateTaskDescription(description);
         CreatedByUserId = createdByUserId;
         ValidateDueDate(dueDate, now);
         DueDate = dueDate;
         Priority = priority;
         CreatedAt = now;
         UpdatedAt = now;
      }

      private void ValidateDueDate(DateOnly? dueDate, DateTime now)
      {
         if (dueDate < DateOnly.FromDateTime(now))
         {
            throw new Exceptions.BusinessRuleException("Due date cannot be in the past.");
         }
      }

      public void Update(Project project, string title, string? description, User? assignee, Enums.TaskItemStatus status, Enums.TaskPriority priority, DateOnly? dueDate, DateTime now)
      {
         EnsureMutable(project);

         // Check everything first, so a rejected update changes nothing.
         var validTitle = ValidateTitle(title);
         var validDescription = ValidateTaskDescription(description);
         EnsureAssignable(project, assignee);

         Title = validTitle;
         Description = validDescription;
         AssignedToUserId = assignee?.Id;
         ChangeStatus(project, status, now);
         Priority = priority;
         DueDate = dueDate;
         UpdatedAt = now;
      }

      private string ValidateTitle(string title)
      {
         var trimmedTitle = title?.Trim();
         if (string.IsNullOrWhiteSpace(trimmedTitle))
         {
            throw new Exceptions.BusinessRuleException("Task title cannot be empty.");
         }
         if (trimmedTitle.Length > TitleMaxLength)
         {
            throw new Exceptions.BusinessRuleException($"Task title cannot exceed {TitleMaxLength} characters.");
         }
         return trimmedTitle;
      }

      private string? ValidateTaskDescription(string? description)
      {
         var trimmedDescription = description?.Trim();
         if (trimmedDescription != null && trimmedDescription.Length > DescriptionMaxLength)
         {
            throw new Exceptions.BusinessRuleException($"Task description cannot exceed {DescriptionMaxLength} characters.");
         }
         return string.IsNullOrEmpty(trimmedDescription) ? null : trimmedDescription;
      }

      public void AssignToUser(Project project, User user, DateTime now)
      {
         EnsureMutable(project);
         EnsureAssignable(project, user);
         AssignedToUserId = user.Id;
         UpdatedAt = now;
      }

      public void UnassignUser(Project project, DateTime now)
      {
         EnsureMutable(project);
         AssignedToUserId = null;
         UpdatedAt = now;
      }

      public void ArchiveTask(Project project, DateTime now)
      {
         if (IsArchived)
            return;

         EnsureMutable(project);
         IsArchived = true;
         UpdatedAt = now;
      }

      public bool IsOverdue(DateTime now) => IsOverdue(Status, DueDate, DateOnly.FromDateTime(now));

      /// <summary>
      /// BR-T12. An open task whose due date is before today (UTC).
      /// </summary>
      public static bool IsOverdue(Enums.TaskItemStatus status, DateOnly? dueDate, DateOnly today)
         => status != Enums.TaskItemStatus.Done && dueDate < today;

      /// <summary>
      /// BR-T9, BR-T11. Neither the task nor its project may be archived.
      /// </summary>
      internal void EnsureMutable(Project project)
      {
         if (project.Id != ProjectId)
         {
            throw new ArgumentException("The task belongs to a different project.", nameof(project));
         }

         project.EnsureMutable();
         if (IsArchived)
         {
            throw new BusinessRuleException("Cannot modify an archived task.");
         }
      }

      /// <summary>
      /// BR-T4. The current assignee may stay, even if they were deactivated since (BR-U6).
      /// </summary>
      private void EnsureAssignable(Project project, User? user)
      {
         if (user is null || user.Id == AssignedToUserId)
         {
            return;
         }

         if (!user.IsActive)
         {
            throw new BusinessRuleException("Tasks can only be assigned to active users.");
         }
         if (!project.IsMember(user.Id))
         {
            throw new BusinessRuleException("Tasks can only be assigned to members of the project.");
         }
      }

      public void ChangeStatus(Project project, Enums.TaskItemStatus newStatus, DateTime now)
      {
         EnsureMutable(project);
         if (Status == newStatus)
         {
            return;
         }

         CompletedAt = newStatus == Enums.TaskItemStatus.Done ? now : null;
         Status = newStatus;
         UpdatedAt = now;
      }
   }
}
