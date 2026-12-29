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

      public Task<int> CountOpenTasksAsync(Guid projectId, Guid assignedToUserId, CancellationToken cancellationToken = default)
         => Task.FromResult(_tasks.Count(task =>
            task.ProjectId == projectId
            && task.AssignedToUserId == assignedToUserId
            && task.Status != TaskItemStatus.Done
            && !task.IsArchived));
   }
}
