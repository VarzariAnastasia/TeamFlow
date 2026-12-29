using Microsoft.AspNetCore.Mvc;
using TeamFlow.Api.Auth;
using TeamFlow.Application.Common;
using TeamFlow.Application.Tasks;

namespace TeamFlow.Api.Controllers
{
   [ApiController]
   [Route("api/dashboard")]
   public sealed class DashboardController : ControllerBase
   {
      private readonly TaskQueryService _tasks;

      public DashboardController(TaskQueryService tasks)
      {
         _tasks = tasks;
      }

      [HttpGet("my-tasks")]
      public Task<PagedResult<TaskListItemDto>> MyTasks([FromQuery] TaskSearchQuery query, CancellationToken cancellationToken)
         => _tasks.SearchMineAsync(User.GetActor(), query, cancellationToken);
   }
}
