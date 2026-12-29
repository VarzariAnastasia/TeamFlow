using Microsoft.AspNetCore.Mvc;
using TeamFlow.Api.Auth;
using TeamFlow.Application.Comments;
using TeamFlow.Application.Tasks;

namespace TeamFlow.Api.Controllers
{
   [ApiController]
   [Route("api")]
   public sealed class CommentsController : ControllerBase
   {
      private readonly CommentService _comments;
      private readonly TaskQueryService _tasks;

      public CommentsController(CommentService comments, TaskQueryService tasks)
      {
         _comments = comments;
         _tasks = tasks;
      }

      [HttpGet("tasks/{taskId:guid}/comments")]
      public Task<IReadOnlyList<TaskCommentDto>> List(Guid taskId, CancellationToken cancellationToken)
         => _tasks.GetCommentsAsync(User.GetActor(), taskId, cancellationToken);

      /// <summary>
      /// A comment has no address of its own, so Location is the list of comments of the task.
      /// </summary>
      [HttpPost("tasks/{taskId:guid}/comments")]
      public async Task<ActionResult<TaskCommentDto>> Add(Guid taskId, SaveCommentCommand command, CancellationToken cancellationToken)
      {
         var comment = await _comments.AddAsync(User.GetActor(), taskId, command, cancellationToken);
         return CreatedAtAction(nameof(List), new { taskId }, comment);
      }

      [HttpPut("comments/{id:guid}")]
      public async Task<IActionResult> Update(Guid id, SaveCommentCommand command, CancellationToken cancellationToken)
      {
         await _comments.UpdateAsync(User.GetActor(), id, command, cancellationToken);
         return NoContent();
      }

      [HttpDelete("comments/{id:guid}")]
      public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
      {
         await _comments.DeleteAsync(User.GetActor(), id, cancellationToken);
         return NoContent();
      }
   }
}
