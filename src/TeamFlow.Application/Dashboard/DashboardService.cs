using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Authorization;
using TeamFlow.Application.Common;
using TeamFlow.Application.Projects;
using TeamFlow.Application.Tasks;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.Dashboard
{
   /// <summary>
   /// US-5.1
   /// </summary>
   public sealed class DashboardService
   {
      private const int RecentTaskCount = 10;

      private readonly IDashboardReader _reader;
      private readonly TaskQueryService _tasks;

      public DashboardService(IDashboardReader reader, TaskQueryService tasks)
      {
         _reader = reader;
         _tasks = tasks;
      }

      public async Task<DashboardSummaryDto> GetSummaryAsync(Actor actor, CancellationToken cancellationToken = default)
      {
         var counts = await _reader.GetCountsAsync(actor.UserId, ProjectAccess.VisibleToUserId(actor), cancellationToken);
         var recent = await _tasks.SearchAsync(
            actor,
            new TaskSearchQuery(SortBy: nameof(TaskSortField.UpdatedAt), SortDirection: "desc", PageSize: RecentTaskCount),
            cancellationToken);

         var byStatus = Enum.GetValues<TaskItemStatus>()
            .Select(status => new TaskStatusCountDto(status, counts.AssignedTaskCounts.GetValueOrDefault(status)))
            .ToList();

         return new DashboardSummaryDto(
            counts.ActiveProjectCount,
            byStatus.Where(count => count.Status != TaskItemStatus.Done).Sum(count => count.Count),
            byStatus,
            recent.Items,
            counts.Projects
               .Select(project => new ProjectProgressDto(
                  project.Id,
                  project.Name,
                  project.Status,
                  Project.CompletionPercentage(project.DoneTaskCount, project.TaskCount)))
               .ToList());
      }

      /// <summary>
      /// AC-5.1.4. The actor's own overdue tasks, most overdue first.
      /// </summary>
      public Task<PagedResult<TaskListItemDto>> GetOverdueTasksAsync(
         Actor actor,
         int page = Paging.DefaultPage,
         int pageSize = Paging.DefaultPageSize,
         CancellationToken cancellationToken = default)
         => _tasks.SearchMineAsync(
            actor,
            new TaskSearchQuery(IsOverdue: true, SortBy: nameof(TaskSortField.DueDate), Page: page, PageSize: pageSize),
            cancellationToken);
   }
}
