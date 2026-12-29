using TeamFlow.Domain.Entities;

namespace TeamFlow.Application.Abstractions
{
   public interface ITaskRepository
   {
      /// <summary>
      /// The project of a task, which never changes (BR-T1). Null when the task does not exist.
      /// </summary>
      Task<Guid?> GetProjectIdAsync(Guid taskId, CancellationToken cancellationToken = default);

      Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

      Task AddAsync(TaskItem task, CancellationToken cancellationToken = default);

      /// <summary>
      /// Throws ConflictException when the task was changed after it was loaded (AC-3.3.3).
      /// </summary>
      Task SaveChangesAsync(CancellationToken cancellationToken = default);

      /// <summary>
      /// BR-P12. Counts the user's tasks in the project that are neither Done nor archived.
      /// Archived tasks cannot be reassigned, so counting them would block removing the member forever.
      /// </summary>
      Task<int> CountOpenTasksAsync(Guid projectId, Guid assignedToUserId, CancellationToken cancellationToken = default);
   }
}
