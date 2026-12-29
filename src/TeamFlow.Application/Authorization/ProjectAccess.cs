using System.Diagnostics.CodeAnalysis;
using TeamFlow.Application.Exceptions;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.Authorization
{
   internal static class ProjectAccess
   {
      public static void RequireCanCreate(Actor actor)
      {
         if (actor.Role is not (UserRole.Administrator or UserRole.ProjectManager))
         {
            throw new ForbiddenException("Only an administrator or a project manager can create projects.");
         }
      }

      /// <summary>
      /// BR-P5. A missing project and a project the actor is not a member of fail identically,
      /// so the response never confirms that the project exists.
      /// </summary>
      public static void RequireCanManage(Actor actor, [NotNull] Project? project, Guid projectId)
      {
         if (project is null || !CanSee(actor, project))
         {
            throw NotFound(projectId);
         }

         if (!IsManager(actor))
         {
            throw new ForbiddenException("Only an administrator or a project manager can manage this project.");
         }
      }

      public static bool CanSee(Actor actor, Project project)
         => actor.Role == UserRole.Administrator || project.IsMember(actor.UserId);

      public static bool IsManager(Actor actor)
         => actor.Role is UserRole.Administrator or UserRole.ProjectManager;

      /// <summary>
      /// AC-2.5.1. The user whose memberships limit what is returned, or null for an administrator, who sees everything.
      /// </summary>
      public static Guid? VisibleToUserId(Actor actor)
         => actor.Role == UserRole.Administrator ? null : actor.UserId;

      public static NotFoundException NotFound(Guid projectId)
         => new($"Project '{projectId}' was not found.");
   }
}
