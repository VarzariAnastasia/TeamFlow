using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Authorization;
using TeamFlow.Application.Common;
using TeamFlow.Application.Exceptions;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.Projects
{
   public sealed class ProjectQueryService
   {
      private static readonly ProjectStatus[] NonArchivedStatuses =
         Enum.GetValues<ProjectStatus>().Where(status => status != ProjectStatus.Archived).ToArray();

      private readonly IProjectReader _reader;

      public ProjectQueryService(IProjectReader reader)
      {
         _reader = reader;
      }

      public async Task<PagedResult<ProjectListItemDto>> SearchAsync(Actor actor, ProjectSearchQuery query, CancellationToken cancellationToken = default)
      {
         var errors = Paging.Validate(query.Page, query.PageSize);
         if (query.Status is ProjectStatus status && !Enum.IsDefined(status))
         {
            errors["Status"] = ["Status is not a valid project status."];
         }

         if (errors.Count > 0)
         {
            throw new FieldValidationException(errors);
         }

         var page = await _reader.SearchAsync(
            new ProjectSearchCriteria(
               string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
               query.Status is ProjectStatus selected ? [selected] : NonArchivedStatuses,
               ProjectAccess.VisibleToUserId(actor),
               query.Page,
               query.PageSize),
            cancellationToken);

         return new PagedResult<ProjectListItemDto>(
            page.Items.Select(ToListItem).ToList(),
            page.TotalCount,
            query.Page,
            query.PageSize);
      }

      public async Task<ProjectDetailsDto> GetAsync(Actor actor, Guid projectId, CancellationToken cancellationToken = default)
      {
         var details = await _reader.GetDetailsAsync(projectId, ProjectAccess.VisibleToUserId(actor), cancellationToken)
            ?? throw ProjectAccess.NotFound(projectId);

         return ToDetails(details);
      }

      private static ProjectListItemDto ToListItem(ProjectSummary project)
         => new(
            project.Id,
            project.Name,
            project.Status,
            project.StartDate,
            project.EndDate,
            project.MemberCount,
            Project.CompletionPercentage(project.DoneTaskCount, project.TaskCount));

      private static ProjectDetailsDto ToDetails(ProjectDetails project)
      {
         var taskCounts = Enum.GetValues<TaskItemStatus>()
            .Select(status => new TaskStatusCountDto(status, project.TaskCounts.GetValueOrDefault(status)))
            .ToList();

         return new ProjectDetailsDto(
            project.Id,
            project.Name,
            project.Description,
            project.StartDate,
            project.EndDate,
            project.Status,
            project.CreatedByName,
            project.Members.Select(member => new ProjectMemberDto(member.UserId, member.Name, member.Role)).ToList(),
            taskCounts,
            Project.CompletionPercentage(
               project.TaskCounts.GetValueOrDefault(TaskItemStatus.Done),
               project.TaskCounts.Values.Sum()));
      }
   }
}
