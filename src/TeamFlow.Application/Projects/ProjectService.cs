using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Authorization;
using TeamFlow.Domain.Entities;

namespace TeamFlow.Application.Projects
{
   public sealed class ProjectService
   {
      private readonly IProjectRepository _projects;
      private readonly TimeProvider _clock;

      public ProjectService(IProjectRepository projects, TimeProvider clock)
      {
         _projects = projects;
         _clock = clock;
      }

      public async Task<ProjectDto> CreateAsync(Actor actor, CreateProjectCommand command, CancellationToken cancellationToken = default)
      {
         ProjectAccess.RequireCanCreate(actor);
         var input = ProjectValidator.Validate(command);

         var project = new Project(input.Name, input.Description, input.StartDate, input.EndDate, actor.UserId, UtcNow());
         await _projects.AddAsync(project, cancellationToken);
         await _projects.SaveChangesAsync(cancellationToken);
         return ToDto(project);
      }

      public async Task<ProjectDto> UpdateAsync(Actor actor, Guid projectId, UpdateProjectCommand command, CancellationToken cancellationToken = default)
      {
         var project = await GetManageableAsync(actor, projectId, cancellationToken);
         var input = ProjectValidator.Validate(command);
         var now = UtcNow();

         // Status first: it can still be rejected (BR-P9), and nothing must have changed by then.
         project.ChangeStatus(command.Status, now);
         project.Update(input.Name, input.Description, input.StartDate, input.EndDate, now);
         await _projects.SaveChangesAsync(cancellationToken);
         return ToDto(project);
      }

      public async Task ArchiveAsync(Actor actor, Guid projectId, CancellationToken cancellationToken = default)
      {
         var project = await GetManageableAsync(actor, projectId, cancellationToken);

         project.Archive(UtcNow());
         await _projects.SaveChangesAsync(cancellationToken);
      }

      private async Task<Project> GetManageableAsync(Actor actor, Guid projectId, CancellationToken cancellationToken)
      {
         var project = await _projects.GetByIdAsync(projectId, cancellationToken);
         ProjectAccess.RequireCanManage(actor, project, projectId);
         return project;
      }

      private DateTime UtcNow() => _clock.GetUtcNow().UtcDateTime;

      private static ProjectDto ToDto(Project project)
         => new(
            project.Id,
            project.Name,
            project.Description,
            project.StartDate,
            project.EndDate,
            project.Status,
            project.CreatedByUserId,
            project.CreatedAt,
            project.UpdatedAt);
   }
}
