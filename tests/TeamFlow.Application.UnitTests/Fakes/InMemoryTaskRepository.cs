using TeamFlow.Application.Abstractions;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.UnitTests.Fakes
{
   public sealed class InMemoryTaskRepository : ITaskRepository
   {
      private readonly List<TaskItem> _tasks = new();

      public IReadOnlyList<TaskItem> Tasks => _tasks;

      public void Add(TaskItem task) => _tasks.Add(task);

      public int SaveCount { get; private set; }

      public Task<Guid?> GetProjectIdAsync(Guid taskId, CancellationToken cancellationToken = default)
         => Task.FromResult(_tasks.SingleOrDefault(task => task.Id == taskId)?.ProjectId);

      public Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
         => Task.FromResult(_tasks.SingleOrDefault(task => task.Id == id));

      public Task AddAsync(TaskItem task, CancellationToken cancellationToken = default)
      {
         _tasks.Add(task);
         return Task.CompletedTask;
      }

      public Task SaveChangesAsync(CancellationToken cancellationToken = default)
      {
         SaveCount++;
         return Task.CompletedTask;
      }

      public Task<int> CountOpenTasksAsync(Guid projectId, Guid assignedToUserId, CancellationToken cancellationToken = default)
         => Task.FromResult(_tasks.Count(task =>
            task.ProjectId == projectId
            && task.AssignedToUserId == assignedToUserId
            && task.Status != TaskItemStatus.Done
            && !task.IsArchived));
   }
}
