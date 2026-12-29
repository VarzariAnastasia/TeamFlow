using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Authorization;
using TeamFlow.Domain.Entities;

namespace TeamFlow.Application.Tasks
{
   internal static class TaskLoader
   {
      /// <summary>
      /// The project is loaded first, because loading it for update locks it. The task read after that is current.
      /// </summary>
      public static async Task<(Project Project, TaskItem Task)> LoadForUpdateAsync(
         IProjectRepository projects,
         ITaskRepository tasks,
         Guid taskId,
         CancellationToken cancellationToken)
      {
         var projectId = await tasks.GetProjectIdAsync(taskId, cancellationToken) ?? throw TaskAccess.NotFound(taskId);
         var project = await projects.GetForUpdateAsync(projectId, cancellationToken) ?? throw TaskAccess.NotFound(taskId);
         var task = await tasks.GetByIdAsync(taskId, cancellationToken) ?? throw TaskAccess.NotFound(taskId);
         return (project, task);
      }
   }
}
