using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TeamFlow.Api.Auth;
using TeamFlow.Application.Common;
using TeamFlow.Application.Projects;

namespace TeamFlow.Api.Controllers
{
   public sealed record AddMemberRequest([Required] Guid? UserId);

   [ApiController]
   [Route("api/projects")]
   public sealed class ProjectsController : ControllerBase
   {
      private readonly ProjectService _projects;
      private readonly ProjectQueryService _queries;

      public ProjectsController(ProjectService projects, ProjectQueryService queries)
      {
         _projects = projects;
         _queries = queries;
      }

      [HttpGet]
      public Task<PagedResult<ProjectListItemDto>> Search([FromQuery] ProjectSearchQuery query, CancellationToken cancellationToken)
         => _queries.SearchAsync(User.GetActor(), query, cancellationToken);

      [HttpGet("{id:guid}")]
      public Task<ProjectDetailsDto> Get(Guid id, CancellationToken cancellationToken)
         => _queries.GetAsync(User.GetActor(), id, cancellationToken);

      [HttpPost]
      public async Task<ActionResult<ProjectDto>> Create(CreateProjectCommand command, CancellationToken cancellationToken)
      {
         var project = await _projects.CreateAsync(User.GetActor(), command, cancellationToken);
         return CreatedAtAction(nameof(Get), new { id = project.Id }, project);
      }

      [HttpPut("{id:guid}")]
      public async Task<IActionResult> Update(Guid id, UpdateProjectCommand command, CancellationToken cancellationToken)
      {
         await _projects.UpdateAsync(User.GetActor(), id, command, cancellationToken);
         return NoContent();
      }

      [HttpPatch("{id:guid}/archive")]
      public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
      {
         await _projects.ArchiveAsync(User.GetActor(), id, cancellationToken);
         return NoContent();
      }

      [HttpPost("{id:guid}/members")]
      public async Task<IActionResult> AddMember(Guid id, AddMemberRequest request, CancellationToken cancellationToken)
      {
         await _projects.AddMemberAsync(User.GetActor(), id, request.UserId!.Value, cancellationToken);
         return NoContent();
      }

      [HttpDelete("{id:guid}/members/{userId:guid}")]
      public async Task<IActionResult> RemoveMember(Guid id, Guid userId, CancellationToken cancellationToken)
      {
         await _projects.RemoveMemberAsync(User.GetActor(), id, userId, cancellationToken);
         return NoContent();
      }
   }
}
