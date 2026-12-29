using Microsoft.EntityFrameworkCore;
using TeamFlow.Application.Abstractions;
using TeamFlow.Domain.Entities;

namespace TeamFlow.Infrastructure.Persistence.Repositories
{
   internal sealed class CommentRepository : ICommentRepository
   {
      private readonly TeamFlowDbContext _db;

      public CommentRepository(TeamFlowDbContext db)
      {
         _db = db;
      }

      public Task<Guid?> GetTaskIdAsync(Guid commentId, CancellationToken cancellationToken = default)
         => _db.Comments
            .Where(comment => comment.Id == commentId)
            .Select(comment => (Guid?)comment.TaskId)
            .SingleOrDefaultAsync(cancellationToken);

      public Task<TaskComment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
         => _db.Comments.SingleOrDefaultAsync(comment => comment.Id == id, cancellationToken);

      public Task AddAsync(TaskComment comment, CancellationToken cancellationToken = default)
      {
         _db.Comments.Add(comment);
         return Task.CompletedTask;
      }

      public void Remove(TaskComment comment) => _db.Comments.Remove(comment);

      public Task SaveChangesAsync(CancellationToken cancellationToken = default)
         => _db.SaveAndCommitAsync(cancellationToken);
   }
}
