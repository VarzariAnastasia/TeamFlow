using System;
using System.Collections.Generic;
using System.Text;

namespace TeamFlow.Domain.Entities
{
   public class TaskComment
   {
      public const int ContentMaxLength = 2000;

      public Guid Id { get; private set; }
      public Guid TaskId { get; private set; }
      public Guid UserId { get; private set; }
      public string Content { get; private set; } = string.Empty;
      public DateTime CreatedAt { get; private set; }
      public DateTime? UpdatedAt { get; private set; }

      // Used by EF Core when loading.
      private TaskComment()
      {
      }

      /// <summary>
      /// BR-C4. Neither the task nor its project may be archived.
      /// </summary>
      public TaskComment(Project project, TaskItem task, Guid userId, string content, DateTime now)
      {
         task.EnsureMutable(project);

         Id = Guid.NewGuid();
         TaskId = task.Id;
         UserId = userId;
         Content = ValidateContent(content);
         CreatedAt = now;
         UpdatedAt = null;
      }

      private string ValidateContent(string content)
      {
         var trimmedContent = content?.Trim();
         if (string.IsNullOrWhiteSpace(trimmedContent))
         {
            throw new Exceptions.BusinessRuleException("Task comment content cannot be empty.");
         }
         if (trimmedContent.Length > ContentMaxLength)
         {
            throw new Exceptions.BusinessRuleException($"Task comment content cannot exceed {ContentMaxLength} characters.");
         }
         return trimmedContent;
      }

      public void UpdateContent(Project project, TaskItem task, string newContent, DateTime now)
      {
         EnsureMutable(project, task);
         Content = ValidateContent(newContent);
         UpdatedAt = now;
      }

      /// <summary>
      /// BR-C4. Deleting is permanent (BR-C3), so there is no state to change here, only the rule to check.
      /// </summary>
      public void EnsureCanBeDeleted(Project project, TaskItem task) => EnsureMutable(project, task);

      private void EnsureMutable(Project project, TaskItem task)
      {
         if (task.Id != TaskId)
         {
            throw new ArgumentException("The comment belongs to a different task.", nameof(task));
         }

         task.EnsureMutable(project);
      }
   }
}
