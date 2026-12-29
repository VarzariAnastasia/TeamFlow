using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Authorization;
using TeamFlow.Application.Exceptions;
using TeamFlow.Application.Tasks;
using TeamFlow.Domain.Entities;

namespace TeamFlow.Application.Comments
{
   public sealed class CommentService
   {
      private readonly ICommentRepository _comments;
      private readonly ITaskRepository _tasks;
      private readonly IProjectRepository _projects;
      private readonly IUserRepository _users;
      private readonly TimeProvider _clock;

      public CommentService(
         ICommentRepository comments,
         ITaskRepository tasks,
         IProjectRepository projects,
         IUserRepository users,
         TimeProvider clock)
      {
         _comments = comments;
         _tasks = tasks;
         _projects = projects;
         _users = users;
         _clock = clock;
      }

      public async Task<TaskCommentDto> AddAsync(Actor actor, Guid taskId, SaveCommentCommand command, CancellationToken cancellationToken = default)
      {
         var (project, task) = await TaskLoader.LoadForUpdateAsync(_projects, _tasks, taskId, cancellationToken);
         TaskAccess.RequireCanSee(actor, project, taskId);

         var content = Validate(command);
         var author = await _users.GetByIdAsync(actor.UserId, cancellationToken)
            ?? throw new InvalidOperationException("The signed-in user does not exist.");

         var comment = new TaskComment(project, task, author.Id, content, UtcNow());
         await _comments.AddAsync(comment, cancellationToken);
         await _comments.SaveChangesAsync(cancellationToken);

         return new TaskCommentDto(
            comment.Id,
            comment.UserId,
            author.FullName,
            comment.Content,
            comment.CreatedAt,
            comment.UpdatedAt,
            CanEdit: true,
            CanDelete: true);
      }

      public async Task UpdateAsync(Actor actor, Guid commentId, SaveCommentCommand command, CancellationToken cancellationToken = default)
      {
         var (project, task, comment) = await LoadAsync(commentId, cancellationToken);
         CommentAccess.RequireCanEdit(actor, project, comment);

         comment.UpdateContent(project, task, Validate(command), UtcNow());
         await _comments.SaveChangesAsync(cancellationToken);
      }

      public async Task DeleteAsync(Actor actor, Guid commentId, CancellationToken cancellationToken = default)
      {
         var (project, task, comment) = await LoadAsync(commentId, cancellationToken);
         CommentAccess.RequireCanDelete(actor, project, comment);

         comment.EnsureCanBeDeleted(project, task);
         _comments.Remove(comment);
         await _comments.SaveChangesAsync(cancellationToken);
      }

      private async Task<(Project Project, TaskItem Task, TaskComment Comment)> LoadAsync(Guid commentId, CancellationToken cancellationToken)
      {
         // The comment last: once the project is locked, nobody else can change or delete it.
         var taskId = await _comments.GetTaskIdAsync(commentId, cancellationToken) ?? throw CommentAccess.NotFound(commentId);
         var (project, task) = await TaskLoader.LoadForUpdateAsync(_projects, _tasks, taskId, cancellationToken);
         var comment = await _comments.GetByIdAsync(commentId, cancellationToken) ?? throw CommentAccess.NotFound(commentId);
         return (project, task, comment);
      }

      /// <summary>
      /// BR-C1
      /// </summary>
      private static string Validate(SaveCommentCommand command)
      {
         var content = command.Content?.Trim();
         if (string.IsNullOrEmpty(content))
         {
            throw FieldValidationException.For("Content", "Content is required.");
         }

         if (content.Length > TaskComment.ContentMaxLength)
         {
            throw FieldValidationException.For("Content", $"Content cannot exceed {TaskComment.ContentMaxLength} characters.");
         }

         return content;
      }

      private DateTime UtcNow() => _clock.GetUtcNow().UtcDateTime;
   }
}
