using TeamFlow.Application.Exceptions;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.Authorization
{
   /// <summary>
   /// The comment rows of the authorization matrix (§4). A missing comment and a comment in a project the actor
   /// cannot see fail identically.
   /// </summary>
   internal static class CommentAccess
   {
      /// <summary>
      /// BR-C2. Not even an administrator can edit someone else's comment.
      /// </summary>
      public static bool IsEditor(Actor actor, Guid authorId) => actor.UserId == authorId;

      /// <summary>
      /// BR-C3
      /// </summary>
      public static bool IsDeleter(Actor actor, Guid authorId)
         => actor.UserId == authorId || actor.Role == UserRole.Administrator;

      public static void RequireCanEdit(Actor actor, Project project, TaskComment comment)
      {
         RequireCanSee(actor, project, comment.Id);
         if (!IsEditor(actor, comment.UserId))
         {
            throw new ForbiddenException("You can only edit your own comments.");
         }
      }

      public static void RequireCanDelete(Actor actor, Project project, TaskComment comment)
      {
         RequireCanSee(actor, project, comment.Id);
         if (!IsDeleter(actor, comment.UserId))
         {
            throw new ForbiddenException("You can only delete your own comments.");
         }
      }

      public static NotFoundException NotFound(Guid commentId) => new($"Comment '{commentId}' was not found.");

      private static void RequireCanSee(Actor actor, Project project, Guid commentId)
      {
         if (!ProjectAccess.CanSee(actor, project))
         {
            throw NotFound(commentId);
         }
      }
   }
}
