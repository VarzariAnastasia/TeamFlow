using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.Abstractions
{
   /// <param name="TaskCount">Non-archived tasks only (BR-P14).</param>
   /// <param name="DoneTaskCount">Non-archived tasks only (BR-P14).</param>
   public sealed record ProjectProgress(Guid Id, string Name, ProjectStatus Status, int TaskCount, int DoneTaskCount);

   /// <param name="AssignedTaskCounts">Non-archived tasks per status. Statuses without tasks may be missing.</param>
   /// <param name="Projects">Every visible project that is not archived, sorted by name.</param>
   public sealed record DashboardCounts(
      int ActiveProjectCount,
      IReadOnlyDictionary<TaskItemStatus, int> AssignedTaskCounts,
      IReadOnlyList<ProjectProgress> Projects);

   /// <summary>
   /// Everything is counted in the database (AC-5.1.7).
   /// </summary>
   public interface IDashboardReader
   {
      /// <param name="userId">Whose assigned tasks are counted.</param>
      /// <param name="visibleToUserId">Only projects this user is a member of. Null means all projects.</param>
      Task<DashboardCounts> GetCountsAsync(Guid userId, Guid? visibleToUserId, CancellationToken cancellationToken = default);
   }
}
