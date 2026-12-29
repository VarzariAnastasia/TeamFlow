using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Authorization;
using TeamFlow.Application.Exceptions;
using TeamFlow.Domain.Entities;

namespace TeamFlow.Application.Projects
{
   public sealed class ProjectService
   {
      private readonly IProjectRepository _projects;
      private readonly IUserRepository _users;
      private readonly ITaskRepository _tasks;
      private readonly TimeProvider _clock;

      public ProjectService(IProjectRepository projects, IUserRepository users, ITaskRepository tasks, TimeProvider clock)
      {
         _projects = projects;
         _users = users;
         _tasks = tasks;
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
         project.ChangeStatus(input.Status, now);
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

      public async Task AddMemberAsync(Actor actor, Guid projectId, Guid userId, CancellationToken cancellationToken = default)
      {
         var project = await GetManageableAsync(actor, projectId, cancellationToken);
         var user = await _users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException($"User '{userId}' was not found.");

         project.AddMember(user, UtcNow());
         await _projects.SaveChangesAsync(cancellationToken);
      }

      public async Task RemoveMemberAsync(Actor actor, Guid projectId, Guid userId, CancellationToken cancellationToken = default)
      {
         var project = await GetManageableAsync(actor, projectId, cancellationToken);
         if (!project.IsMember(userId))
         {
            throw new NotFoundException($"User '{userId}' is not a member of this project.");
         }

         var openTaskCount = await _tasks.CountOpenTasksAsync(projectId, userId, cancellationToken);
         project.RemoveMember(userId, openTaskCount, UtcNow());
         await _projects.SaveChangesAsync(cancellationToken);
      }

      private async Task<Project> GetManageableAsync(Actor actor, Guid projectId, CancellationToken cancellationToken)
      {
         var project = await _projects.GetForUpdateAsync(projectId, cancellationToken);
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
