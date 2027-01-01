using Microsoft.AspNetCore.Mvc;
using TeamFlow.Api.Auth;
using TeamFlow.Application.Common;
using TeamFlow.Application.Dashboard;
using TeamFlow.Application.Tasks;

namespace TeamFlow.Api.Controllers
{
   [ApiController]
   [Route("api/dashboard")]
   public sealed class DashboardController : ControllerBase
   {
      private readonly DashboardService _dashboard;
      private readonly TaskQueryService _tasks;

      public DashboardController(DashboardService dashboard, TaskQueryService tasks)
      {
         _dashboard = dashboard;
         _tasks = tasks;
      }

      [HttpGet("summary")]
      public Task<DashboardSummaryDto> Summary(CancellationToken cancellationToken)
         => _dashboard.GetSummaryAsync(User.GetActor(), cancellationToken);

      [HttpGet("my-tasks")]
      public Task<PagedResult<TaskListItemDto>> MyTasks([FromQuery] TaskSearchQuery query, CancellationToken cancellationToken)
         => _tasks.SearchMineAsync(User.GetActor(), query, cancellationToken);

      [HttpGet("overdue-tasks")]
      public Task<PagedResult<TaskListItemDto>> OverdueTasks(
         CancellationToken cancellationToken,
         [FromQuery] int page = Paging.DefaultPage,
         [FromQuery] int pageSize = Paging.DefaultPageSize)
         => _dashboard.GetOverdueTasksAsync(User.GetActor(), page, pageSize, cancellationToken);
   }
}
