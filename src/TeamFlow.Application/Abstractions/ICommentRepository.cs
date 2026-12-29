using TeamFlow.Domain.Entities;

namespace TeamFlow.Application.Abstractions
{
   public interface ICommentRepository
   {
      /// <summary>
      /// The task of a comment, which never changes. Null when the comment does not exist.
      /// </summary>
      Task<Guid?> GetTaskIdAsync(Guid commentId, CancellationToken cancellationToken = default);

      Task<TaskComment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

      Task AddAsync(TaskComment comment, CancellationToken cancellationToken = default);

      /// <summary>
      /// Deletes the comment permanently on SaveChangesAsync (BR-C3).
      /// </summary>
      void Remove(TaskComment comment);

      Task SaveChangesAsync(CancellationToken cancellationToken = default);
   }
}
