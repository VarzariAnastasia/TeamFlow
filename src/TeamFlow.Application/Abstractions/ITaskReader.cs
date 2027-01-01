using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.Abstractions
{
   public enum TaskSortField
   {
      DueDate,
      Priority,
      Status,
      CreatedAt,
      UpdatedAt,
      Title
   }

   /// <param name="DueBefore">Exclusive.</param>
   /// <param name="DueAfter">Exclusive.</param>
   /// <param name="Today">The date used for IsOverdue (BR-T12).</param>
   /// <param name="VisibleToUserId">Only tasks in projects this user is a member of. Null means all projects.</param>
   public sealed record TaskSearchCriteria(
      Guid? ProjectId,
      IReadOnlyCollection<TaskItemStatus> Statuses,
      TaskPriority? Priority,
      Guid? AssignedToUserId,
      DateOnly? DueBefore,
      DateOnly? DueAfter,
      bool? IsOverdue,
      DateOnly Today,
      string? Search,
      TaskSortField SortBy,
      bool Descending,
      Guid? VisibleToUserId,
      int Page,
      int PageSize);

   public sealed record TaskSummary(
      Guid Id,
      string Title,
      Guid ProjectId,
      string ProjectName,
      Guid? AssignedToUserId,
      string? AssigneeName,
      TaskItemStatus Status,
      TaskPriority Priority,
      DateOnly? DueDate,
      DateTime UpdatedAt);

   public sealed record TaskSearchPage(IReadOnlyList<TaskSummary> Items, int TotalCount);

   public sealed record TaskCommentSummary(
      Guid Id,
      Guid UserId,
      string AuthorName,
      string Content,
      DateTime CreatedAt,
      DateTime? UpdatedAt);

   public sealed record TaskDetails(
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
      DateTime CreatedAt,
      DateTime UpdatedAt,
      DateTime? CompletedAt,
      bool IsArchived,
      bool IsProjectArchived,
      IReadOnlyList<TaskCommentSummary> Comments);

   /// <summary>
   /// Read-only task queries. Everything is filtered, sorted and paged in the database (AC-3.6.4).
   /// </summary>
   public interface ITaskReader
   {
      /// <summary>
      /// Never returns archived tasks (AC-3.6.3). Tasks without a due date come last when sorting by due date,
      /// in both directions. Equal values are sorted by id, so that paging is stable.
      /// </summary>
      Task<TaskSearchPage> SearchAsync(TaskSearchCriteria criteria, CancellationToken cancellationToken = default);

      /// <summary>
      /// Returns null when the task does not exist or is not visible to the given user. Comments are oldest first (BR-C5).
      /// </summary>
      Task<TaskDetails?> GetDetailsAsync(Guid taskId, Guid? visibleToUserId, CancellationToken cancellationToken = default);
   }
}
