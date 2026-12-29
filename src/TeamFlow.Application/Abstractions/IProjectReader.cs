using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.Abstractions
{
   /// <param name="VisibleToUserId">Only projects this user is a member of. Null means all projects.</param>
   public sealed record ProjectSearchCriteria(
      string? Search,
      IReadOnlyCollection<ProjectStatus> Statuses,
      Guid? VisibleToUserId,
      int Page,
      int PageSize);

   /// <param name="TaskCount">Non-archived tasks only (BR-P14).</param>
   /// <param name="DoneTaskCount">Non-archived tasks only (BR-P14).</param>
   public sealed record ProjectSummary(
      Guid Id,
      string Name,
      ProjectStatus Status,
      DateTime StartDate,
      DateTime? EndDate,
      int MemberCount,
      int TaskCount,
      int DoneTaskCount);

   public sealed record ProjectSearchPage(IReadOnlyList<ProjectSummary> Items, int TotalCount);

   public sealed record ProjectMemberSummary(Guid UserId, string Name, UserRole Role);

   /// <param name="TaskCounts">Non-archived tasks per status. Statuses without tasks may be missing.</param>
   public sealed record ProjectDetails(
      Guid Id,
      string Name,
      string? Description,
      DateTime StartDate,
      DateTime? EndDate,
      ProjectStatus Status,
      string CreatedByName,
      IReadOnlyList<ProjectMemberSummary> Members,
      IReadOnlyDictionary<TaskItemStatus, int> TaskCounts);

   /// <summary>
   /// Read-only project queries. Everything is filtered, counted and paged in the database (AC-PG-5).
   /// </summary>
   public interface IProjectReader
   {
      /// <summary>
      /// Name search is case-insensitive. Sorted by name, then id, so that paging is stable.
      /// </summary>
      Task<ProjectSearchPage> SearchAsync(ProjectSearchCriteria criteria, CancellationToken cancellationToken = default);

      /// <summary>
      /// Returns null when the project does not exist or is not visible to the given user. Members are sorted by name.
      /// </summary>
      Task<ProjectDetails?> GetDetailsAsync(Guid projectId, Guid? visibleToUserId, CancellationToken cancellationToken = default);
   }
}
