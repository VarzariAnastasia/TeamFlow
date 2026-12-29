using Microsoft.EntityFrameworkCore;
using TeamFlow.Application.Abstractions;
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

      public Task<int> CountOpenTasksAsync(Guid projectId, Guid assignedToUserId, CancellationToken cancellationToken = default)
         => _db.Tasks.CountAsync(
            task => task.ProjectId == projectId
               && task.AssignedToUserId == assignedToUserId
               && task.Status != TaskItemStatus.Done
               && !task.IsArchived,
            cancellationToken);
   }
}
