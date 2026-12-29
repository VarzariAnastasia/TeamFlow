using TeamFlow.Application.Abstractions;
using TeamFlow.Domain.Entities;

namespace TeamFlow.Application.UnitTests.Fakes
{
   public sealed class InMemoryCommentRepository : ICommentRepository
   {
      private readonly List<TaskComment> _comments = new();

      public IReadOnlyList<TaskComment> Comments => _comments;

      public int SaveCount { get; private set; }

      public Task<Guid?> GetTaskIdAsync(Guid commentId, CancellationToken cancellationToken = default)
         => Task.FromResult(_comments.SingleOrDefault(comment => comment.Id == commentId)?.TaskId);

      public Task<TaskComment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
         => Task.FromResult(_comments.SingleOrDefault(comment => comment.Id == id));

      public Task AddAsync(TaskComment comment, CancellationToken cancellationToken = default)
      {
         _comments.Add(comment);
         return Task.CompletedTask;
      }

      public void Remove(TaskComment comment) => _comments.Remove(comment);

      public Task SaveChangesAsync(CancellationToken cancellationToken = default)
      {
         SaveCount++;
         return Task.CompletedTask;
      }
   }
}
