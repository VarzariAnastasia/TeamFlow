using TeamFlow.Application.Projects;
using TeamFlow.Application.Tasks;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.Dashboard
{
   public sealed record ProjectProgressDto(Guid Id, string Name, ProjectStatus Status, int CompletionPercentage);

   /// <param name="ActiveProjectCount">AC-5.1.1</param>
   /// <param name="MyOpenTaskCount">AC-5.1.2</param>
   /// <param name="MyTasksByStatus">AC-5.1.3. Always one entry per status, including 0.</param>
   /// <param name="RecentlyUpdatedTasks">AC-5.1.5. Newest change first, not only the user's own tasks.</param>
   /// <param name="Projects">AC-5.1.6. Sorted by name.</param>
   public sealed record DashboardSummaryDto(
      int ActiveProjectCount,
      int MyOpenTaskCount,
      IReadOnlyList<TaskStatusCountDto> MyTasksByStatus,
      IReadOnlyList<TaskListItemDto> RecentlyUpdatedTasks,
      IReadOnlyList<ProjectProgressDto> Projects);
}
