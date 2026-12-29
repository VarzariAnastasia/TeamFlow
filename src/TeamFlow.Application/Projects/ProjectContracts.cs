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
      ProjectStatus Status);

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
}
