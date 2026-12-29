using TeamFlow.Application.Exceptions;
using TeamFlow.Domain.Entities;

namespace TeamFlow.Application.Authorization
{
   /// <summary>
   /// The task rows of the authorization matrix (§4). A missing task and a task in a project the actor
   /// cannot see fail identically.
   /// </summary>
   internal static class TaskAccess
   {
      public static void RequireCanManage(Actor actor, Project project, Guid taskId)
      {
         RequireCanSee(actor, project, taskId);
         if (!ProjectAccess.IsManager(actor))
         {
            throw new ForbiddenException("Only an administrator or a project manager can manage tasks.");
         }
      }

      public static void RequireCanChangeStatus(Actor actor, Project project, TaskItem task)
      {
         RequireCanSee(actor, project, task.Id);
         if (!ProjectAccess.IsManager(actor) && task.AssignedToUserId != actor.UserId)
         {
            throw new ForbiddenException("You can only change the status of tasks assigned to you.");
         }
      }

      public static NotFoundException NotFound(Guid taskId) => new($"Task '{taskId}' was not found.");

      public static void RequireCanSee(Actor actor, Project project, Guid taskId)
      {
         if (!ProjectAccess.CanSee(actor, project))
         {
            throw NotFound(taskId);
         }
      }
   }
}
