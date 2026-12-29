namespace TeamFlow.Application.Abstractions
{
   public interface ITaskRepository
   {
      /// <summary>
      /// BR-P12. Counts the user's tasks in the project that are neither Done nor archived.
      /// Archived tasks cannot be reassigned, so counting them would block removing the member forever.
      /// </summary>
      Task<int> CountOpenTasksAsync(Guid projectId, Guid assignedToUserId, CancellationToken cancellationToken = default);
   }
}
