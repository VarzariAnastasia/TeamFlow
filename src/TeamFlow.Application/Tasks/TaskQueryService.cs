using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Authorization;
using TeamFlow.Application.Common;
using TeamFlow.Application.Exceptions;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.Tasks
{
   public sealed class TaskQueryService
   {
      private static readonly TaskItemStatus[] AllStatuses = Enum.GetValues<TaskItemStatus>();
      private static readonly TaskItemStatus[] OpenStatuses = AllStatuses.Where(status => status != TaskItemStatus.Done).ToArray();

      private readonly ITaskReader _reader;
      private readonly TimeProvider _clock;

      public TaskQueryService(ITaskReader reader, TimeProvider clock)
      {
         _reader = reader;
         _clock = clock;
      }

      public Task<PagedResult<TaskListItemDto>> SearchAsync(Actor actor, TaskSearchQuery query, CancellationToken cancellationToken = default)
         => SearchAsync(actor, query, AllStatuses, cancellationToken);

      /// <summary>
      /// US-3.7. Only the actor's own tasks. Done tasks are left out unless filtered for.
      /// </summary>
      public Task<PagedResult<TaskListItemDto>> SearchMineAsync(Actor actor, TaskSearchQuery query, CancellationToken cancellationToken = default)
         => SearchAsync(actor, query with { AssignedToUserId = actor.UserId }, OpenStatuses, cancellationToken);

      public async Task<TaskDetailsDto> GetAsync(Actor actor, Guid taskId, CancellationToken cancellationToken = default)
      {
         var task = await _reader.GetDetailsAsync(taskId, ProjectAccess.VisibleToUserId(actor), cancellationToken)
            ?? throw TaskAccess.NotFound(taskId);

         return new TaskDetailsDto(
            task.Id,
            task.ProjectId,
            task.ProjectName,
            task.Title,
            task.Description,
            task.AssignedToUserId,
            task.AssigneeName,
            task.CreatedByUserId,
            task.CreatedByName,
            task.Status,
            task.Priority,
            task.DueDate,
            TaskItem.IsOverdue(task.Status, task.DueDate, Today()),
            task.CreatedAt,
            task.UpdatedAt,
            task.CompletedAt,
            task.IsArchived,
            ToCommentDtos(actor, task));
      }

      /// <summary>
      /// US-4.2. Oldest first (BR-C5).
      /// </summary>
      public async Task<IReadOnlyList<TaskCommentDto>> GetCommentsAsync(Actor actor, Guid taskId, CancellationToken cancellationToken = default)
      {
         var task = await _reader.GetDetailsAsync(taskId, ProjectAccess.VisibleToUserId(actor), cancellationToken)
            ?? throw TaskAccess.NotFound(taskId);

         return ToCommentDtos(actor, task);
      }

      private static List<TaskCommentDto> ToCommentDtos(Actor actor, TaskDetails task)
      {
         // BR-C4. Nothing can be changed on an archived task or in an archived project.
         var isMutable = !task.IsArchived && !task.IsProjectArchived;
         return task.Comments
            .Select(comment => new TaskCommentDto(
               comment.Id,
               comment.UserId,
               comment.AuthorName,
               comment.Content,
               comment.CreatedAt,
               comment.UpdatedAt,
               isMutable && CommentAccess.IsEditor(actor, comment.UserId),
               isMutable && CommentAccess.IsDeleter(actor, comment.UserId)))
            .ToList();
      }

      private async Task<PagedResult<TaskListItemDto>> SearchAsync(
         Actor actor,
         TaskSearchQuery query,
         TaskItemStatus[] defaultStatuses,
         CancellationToken cancellationToken)
      {
         var (sortBy, descending) = Validate(query);
         var today = Today();

         var page = await _reader.SearchAsync(
            new TaskSearchCriteria(
               query.ProjectId,
               query.Status is TaskItemStatus status ? [status] : defaultStatuses,
               query.Priority,
               query.AssignedToUserId,
               query.DueBefore,
               query.DueAfter,
               query.IsOverdue,
               today,
               string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
               sortBy,
               descending,
               ProjectAccess.VisibleToUserId(actor),
               query.Page,
               query.PageSize),
            cancellationToken);

         return new PagedResult<TaskListItemDto>(
            page.Items
               .Select(task => new TaskListItemDto(
                  task.Id,
                  task.Title,
                  task.ProjectId,
                  task.ProjectName,
                  task.AssignedToUserId,
                  task.AssigneeName,
                  task.Status,
                  task.Priority,
                  task.DueDate,
                  TaskItem.IsOverdue(task.Status, task.DueDate, today),
                  task.UpdatedAt))
               .ToList(),
            page.TotalCount,
            query.Page,
            query.PageSize);
      }

      private static (TaskSortField SortBy, bool Descending) Validate(TaskSearchQuery query)
      {
         var errors = Paging.Validate(query.Page, query.PageSize);

         if (query.Status is TaskItemStatus status && !Enum.IsDefined(status))
         {
            errors["Status"] = ["Status is not a valid task status."];
         }

         if (query.Priority is TaskPriority priority && !Enum.IsDefined(priority))
         {
            errors["Priority"] = ["Priority is not a valid task priority."];
         }

         // Compared by name, because Enum.TryParse would also accept numbers.
         var fields = Enum.GetValues<TaskSortField>();
         var sortBy = string.IsNullOrWhiteSpace(query.SortBy)
            ? TaskSortField.DueDate
            : fields.Cast<TaskSortField?>().FirstOrDefault(field => IsSame(field.ToString(), query.SortBy));
         if (sortBy is null)
         {
            errors["SortBy"] = [$"Tasks can only be sorted by: {string.Join(", ", fields)}."];
         }

         var descending = IsSame("desc", query.SortDirection);
         if (!descending && !string.IsNullOrWhiteSpace(query.SortDirection) && !IsSame("asc", query.SortDirection))
         {
            errors["SortDirection"] = ["Sort direction must be asc or desc."];
         }

         if (errors.Count > 0)
         {
            throw new FieldValidationException(errors);
         }

         return (sortBy!.Value, descending);
      }

      private static bool IsSame(string? expected, string? actual)
         => string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase);

      private DateOnly Today() => DateOnly.FromDateTime(_clock.GetUtcNow().UtcDateTime);
   }
}
