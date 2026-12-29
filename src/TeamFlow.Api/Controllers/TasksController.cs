using Microsoft.AspNetCore.Mvc;
using TeamFlow.Api.Auth;
using TeamFlow.Application.Common;
using TeamFlow.Application.Tasks;

namespace TeamFlow.Api.Controllers
{
   [ApiController]
   [Route("api/tasks")]
   public sealed class TasksController : ControllerBase
   {
      private readonly TaskService _tasks;
      private readonly TaskQueryService _queries;

      public TasksController(TaskService tasks, TaskQueryService queries)
      {
         _tasks = tasks;
         _queries = queries;
      }

      [HttpGet]
      public Task<PagedResult<TaskListItemDto>> Search([FromQuery] TaskSearchQuery query, CancellationToken cancellationToken)
         => _queries.SearchAsync(User.GetActor(), query, cancellationToken);

      [HttpGet("{id:guid}")]
      public Task<TaskDetailsDto> Get(Guid id, CancellationToken cancellationToken)
         => _queries.GetAsync(User.GetActor(), id, cancellationToken);

      [HttpPost]
      public async Task<ActionResult<TaskDto>> Create(CreateTaskCommand command, CancellationToken cancellationToken)
      {
         var task = await _tasks.CreateAsync(User.GetActor(), command, cancellationToken);
         return CreatedAtAction(nameof(Get), new { id = task.Id }, task);
      }

      [HttpPut("{id:guid}")]
      public async Task<IActionResult> Update(Guid id, UpdateTaskCommand command, CancellationToken cancellationToken)
      {
         await _tasks.UpdateAsync(User.GetActor(), id, command, cancellationToken);
         return NoContent();
      }

      [HttpPatch("{id:guid}/status")]
      public async Task<IActionResult> ChangeStatus(Guid id, ChangeTaskStatusCommand command, CancellationToken cancellationToken)
      {
         await _tasks.ChangeStatusAsync(User.GetActor(), id, command, cancellationToken);
         return NoContent();
      }

      /// <summary>
      /// Archives the task; it stays in the database (BR-T11).
      /// </summary>
      [HttpDelete("{id:guid}")]
      public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
      {
         await _tasks.ArchiveAsync(User.GetActor(), id, cancellationToken);
         return NoContent();
      }
   }
}
