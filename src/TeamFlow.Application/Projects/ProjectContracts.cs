using TeamFlow.Application.Common;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.Projects
{
   public sealed record CreateProjectCommand(
      string? Name,
      string? Description,
      DateTime? StartDate,
      DateTime? EndDate);

   public sealed record UpdateProjectCommand(
      string? Name,
      string? Description,
      DateTime? StartDate,
      DateTime? EndDate,
      ProjectStatus? Status);

   public sealed record ProjectDto(
      Guid Id,
      string Name,
      string? Description,
      DateTime StartDate,
      DateTime? EndDate,
      ProjectStatus Status,
      Guid CreatedByUserId,
      DateTime CreatedAt,
      DateTime? UpdatedAt);

   /// <summary>
   /// Without a status, archived projects are left out (AC-2.5.2).
   /// </summary>
   public sealed record ProjectSearchQuery(
      string? Search,
      ProjectStatus? Status,
      int Page = Paging.DefaultPage,
      int PageSize = Paging.DefaultPageSize);

   public sealed record ProjectListItemDto(
      Guid Id,
      string Name,
      ProjectStatus Status,
      DateTime StartDate,
      DateTime? EndDate,
      int MemberCount,
      int CompletionPercentage);

   /// <summary>
   /// AC-2.6.1. No email or other personal data. UserId is needed to remove a member.
   /// </summary>
   public sealed record ProjectMemberDto(Guid UserId, string Name, UserRole Role);

   public sealed record TaskStatusCountDto(TaskItemStatus Status, int Count);

   public sealed record ProjectDetailsDto(
      Guid Id,
      string Name,
      string? Description,
      DateTime StartDate,
      DateTime? EndDate,
      ProjectStatus Status,
      string CreatedByName,
      IReadOnlyList<ProjectMemberDto> Members,
      IReadOnlyList<TaskStatusCountDto> TaskCounts,
      int CompletionPercentage);
}
