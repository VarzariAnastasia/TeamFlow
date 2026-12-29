using Microsoft.EntityFrameworkCore;
using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Exceptions;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Infrastructure.Persistence.Repositories
{
   internal sealed class TaskRepository : ITaskRepository
   {
      private readonly TeamFlowDbContext _db;

      public TaskRepository(TeamFlowDbContext db)
      {
         _db = db;
      }

      public Task<Guid?> GetProjectIdAsync(Guid taskId, CancellationToken cancellationToken = default)
         => _db.Tasks
            .Where(task => task.Id == taskId)
            .Select(task => (Guid?)task.ProjectId)
            .SingleOrDefaultAsync(cancellationToken);

      public Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
         => _db.Tasks.SingleOrDefaultAsync(task => task.Id == id, cancellationToken);

      public Task AddAsync(TaskItem task, CancellationToken cancellationToken = default)
      {
         _db.Tasks.Add(task);
         return Task.CompletedTask;
      }

      public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
      {
         try
         {
            await _db.SaveAndCommitAsync(cancellationToken);
         }
         catch (DbUpdateConcurrencyException)
         {
            throw new ConflictException("The task was changed by someone else. Reload it and try again.");
         }
      }

      public Task<int> CountOpenTasksAsync(Guid projectId, Guid assignedToUserId, CancellationToken cancellationToken = default)
         => _db.Tasks.CountAsync(
            task => task.ProjectId == projectId
               && task.AssignedToUserId == assignedToUserId
               && task.Status != TaskItemStatus.Done
               && !task.IsArchived,
            cancellationToken);
   }
}
