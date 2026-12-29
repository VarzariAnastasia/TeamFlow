using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Authorization;
using TeamFlow.Application.Exceptions;
using TeamFlow.Domain.Entities;

namespace TeamFlow.Application.Tasks
{
   public sealed class TaskService
   {
      private readonly ITaskRepository _tasks;
      private readonly IProjectRepository _projects;
      private readonly IUserRepository _users;
      private readonly TimeProvider _clock;

      public TaskService(ITaskRepository tasks, IProjectRepository projects, IUserRepository users, TimeProvider clock)
      {
         _tasks = tasks;
         _projects = projects;
         _users = users;
         _clock = clock;
      }

      public async Task<TaskDto> CreateAsync(Actor actor, CreateTaskCommand command, CancellationToken cancellationToken = default)
      {
         if (command.ProjectId is not Guid projectId)
         {
            throw FieldValidationException.For("ProjectId", "Project is required.");
         }

         var project = await _projects.GetForUpdateAsync(projectId, cancellationToken);
         ProjectAccess.RequireCanManage(actor, project, projectId);

         var now = UtcNow();
         var input = TaskValidator.Validate(command, DateOnly.FromDateTime(now));
         var assignee = await GetAssigneeAsync(command.AssignedToUserId, cancellationToken);

         var task = new TaskItem(project, input.Title, input.Description, actor.UserId, command.DueDate, now, input.Priority);
         if (assignee is not null)
         {
            task.AssignToUser(project, assignee, now);
         }

         await _tasks.AddAsync(task, cancellationToken);
         await _tasks.SaveChangesAsync(cancellationToken);
         return ToDto(task);
      }

      public async Task<TaskDto> UpdateAsync(Actor actor, Guid taskId, UpdateTaskCommand command, CancellationToken cancellationToken = default)
      {
         var (project, task) = await TaskLoader.LoadForUpdateAsync(_projects, _tasks, taskId, cancellationToken);
         TaskAccess.RequireCanManage(actor, project, taskId);

         var input = TaskValidator.Validate(command);
         if (ToUtc(command.UpdatedAt!.Value) != task.UpdatedAt)
         {
            throw new ConflictException("The task was changed by someone else. Reload it and try again.");
         }

         var assignee = await GetAssigneeAsync(command.AssignedToUserId, cancellationToken);
         task.Update(project, input.Title, input.Description, assignee, task.Status, input.Priority, command.DueDate, UtcNow());
         await _tasks.SaveChangesAsync(cancellationToken);
         return ToDto(task);
      }

      public async Task ChangeStatusAsync(Actor actor, Guid taskId, ChangeTaskStatusCommand command, CancellationToken cancellationToken = default)
      {
         var (project, task) = await TaskLoader.LoadForUpdateAsync(_projects, _tasks, taskId, cancellationToken);
         TaskAccess.RequireCanChangeStatus(actor, project, task);

         if (command.Status is not { } status || !Enum.IsDefined(status))
         {
            throw FieldValidationException.For("Status", "A valid task status is required.");
         }

         task.ChangeStatus(project, status, UtcNow());
         await _tasks.SaveChangesAsync(cancellationToken);
      }

      public async Task ArchiveAsync(Actor actor, Guid taskId, CancellationToken cancellationToken = default)
      {
         var (project, task) = await TaskLoader.LoadForUpdateAsync(_projects, _tasks, taskId, cancellationToken);
         TaskAccess.RequireCanManage(actor, project, taskId);

         task.ArchiveTask(project, UtcNow());
         await _tasks.SaveChangesAsync(cancellationToken);
      }

      private async Task<User?> GetAssigneeAsync(Guid? userId, CancellationToken cancellationToken)
      {
         if (userId is not Guid id)
         {
            return null;
         }

         return await _users.GetByIdAsync(id, cancellationToken)
            ?? throw FieldValidationException.For("AssignedToUserId", "The user does not exist.");
      }

      private DateTime UtcNow() => _clock.GetUtcNow().UtcDateTime;

      private static DateTime ToUtc(DateTime value)
         => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value;

      private static TaskDto ToDto(TaskItem task)
         => new(
            task.Id,
            task.ProjectId,
            task.Title,
            task.Description,
            task.AssignedToUserId,
            task.CreatedByUserId,
            task.Status,
            task.Priority,
            task.DueDate,
            task.CreatedAt,
            task.UpdatedAt,
            task.CompletedAt);
   }
}
