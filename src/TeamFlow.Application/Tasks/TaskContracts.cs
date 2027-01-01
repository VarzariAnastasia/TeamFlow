using TeamFlow.Application.Common;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.Tasks
{
   /// <param name="Priority">Medium when not given (BR-T3).</param>
   public sealed record CreateTaskCommand(
      Guid? ProjectId,
      string? Title,
      string? Description,
      Guid? AssignedToUserId,
      TaskPriority? Priority,
      DateOnly? DueDate);

   /// <param name="AssignedToUserId">Null unassigns the task (AC-3.2.4).</param>
   /// <param name="UpdatedAt">
   /// The value the task had when it was loaded. If the task has changed since, the update is rejected (AC-3.3.3).
   /// </param>
   public sealed record UpdateTaskCommand(
      string? Title,
      string? Description,
      Guid? AssignedToUserId,
      TaskPriority? Priority,
      DateOnly? DueDate,
      DateTime? UpdatedAt);

   public sealed record ChangeTaskStatusCommand(TaskItemStatus? Status);

   public sealed record TaskDto(
      Guid Id,
      Guid ProjectId,
      string Title,
      string? Description,
      Guid? AssignedToUserId,
      Guid CreatedByUserId,
      TaskItemStatus Status,
      TaskPriority Priority,
      DateOnly? DueDate,
      DateTime CreatedAt,
      DateTime UpdatedAt,
      DateTime? CompletedAt);

   /// <param name="DueBefore">Exclusive.</param>
   /// <param name="DueAfter">Exclusive.</param>
   /// <param name="SortBy">dueDate (default), priority, status, createdAt, updatedAt or title.</param>
   /// <param name="SortDirection">asc (default) or desc.</param>
   public sealed record TaskSearchQuery(
      Guid? ProjectId = null,
      TaskItemStatus? Status = null,
      TaskPriority? Priority = null,
      Guid? AssignedToUserId = null,
      DateOnly? DueBefore = null,
      DateOnly? DueAfter = null,
      bool? IsOverdue = null,
      string? Search = null,
      string? SortBy = null,
      string? SortDirection = null,
      int Page = Paging.DefaultPage,
      int PageSize = Paging.DefaultPageSize);

   public sealed record TaskListItemDto(
      Guid Id,
      string Title,
      Guid ProjectId,
      string ProjectName,
      Guid? AssignedToUserId,
      string? AssigneeName,
      TaskItemStatus Status,
      TaskPriority Priority,
      DateOnly? DueDate,
      bool IsOverdue,
      DateTime UpdatedAt);

   /// <param name="CanEdit">Whether the signed-in user can edit this comment now (AC-4.2.2).</param>
   /// <param name="CanDelete">Whether the signed-in user can delete this comment now (AC-4.2.2).</param>
   public sealed record TaskCommentDto(
      Guid Id,
      Guid UserId,
      string AuthorName,
      string Content,
      DateTime CreatedAt,
      DateTime? UpdatedAt,
      bool CanEdit,
      bool CanDelete);

   public sealed record TaskDetailsDto(
      Guid Id,
      Guid ProjectId,
      string ProjectName,
      string Title,
      string? Description,
      Guid? AssignedToUserId,
      string? AssigneeName,
      Guid CreatedByUserId,
      string CreatedByName,
      TaskItemStatus Status,
      TaskPriority Priority,
      DateOnly? DueDate,
      bool IsOverdue,
      DateTime CreatedAt,
      DateTime UpdatedAt,
      DateTime? CompletedAt,
      bool IsArchived,
      IReadOnlyList<TaskCommentDto> Comments);
}
