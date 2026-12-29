using Microsoft.EntityFrameworkCore;
using TeamFlow.Application.Abstractions;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Infrastructure.Persistence.Repositories
{
   internal sealed class ProjectReader : IProjectReader
   {
      private readonly TeamFlowDbContext _db;

      public ProjectReader(TeamFlowDbContext db)
      {
         _db = db;
      }

      public async Task<ProjectSearchPage> SearchAsync(ProjectSearchCriteria criteria, CancellationToken cancellationToken = default)
      {
         var statuses = criteria.Statuses.ToList();
         var query = VisibleProjects(criteria.VisibleToUserId)
            .Where(project => statuses.Contains(project.Status));

         if (criteria.Search is string search)
         {
            query = query.Where(project => project.Name.Contains(search));
         }

         var totalCount = await query.CountAsync(cancellationToken);
         var items = await query
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .Select(project => new ProjectSummary(
               project.Id,
               project.Name,
               project.Status,
               project.StartDate,
               project.EndDate,
               project.Members.Count(),
               _db.Tasks.Count(task => task.ProjectId == project.Id && !task.IsArchived),
               _db.Tasks.Count(task => task.ProjectId == project.Id && !task.IsArchived && task.Status == TaskItemStatus.Done)))
            .ToListAsync(cancellationToken);

         return new ProjectSearchPage(items, totalCount);
      }

      public async Task<ProjectDetails?> GetDetailsAsync(Guid projectId, Guid? visibleToUserId, CancellationToken cancellationToken = default)
      {
         var found = await VisibleProjects(visibleToUserId)
            .Where(project => project.Id == projectId)
            .Select(project => new
            {
               Project = project,
               CreatedByName = _db.Users
                  .Where(user => user.Id == project.CreatedByUserId)
                  .Select(user => user.FirstName + " " + user.LastName)
                  .First()
            })
            .SingleOrDefaultAsync(cancellationToken);

         if (found is null)
         {
            return null;
         }

         var members = await _db.Set<ProjectMember>()
            .Where(member => member.ProjectId == projectId)
            .Join(_db.Users, member => member.UserId, user => user.Id, (member, user) => user)
            .OrderBy(user => user.FirstName)
            .ThenBy(user => user.LastName)
            .ThenBy(user => user.Id)
            .Select(user => new ProjectMemberSummary(user.Id, user.FirstName + " " + user.LastName, user.Role))
            .ToListAsync(cancellationToken);

         var taskCounts = await _db.Tasks
            .Where(task => task.ProjectId == projectId && !task.IsArchived)
            .GroupBy(task => task.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Status, group => group.Count, cancellationToken);

         return new ProjectDetails(
            found.Project.Id,
            found.Project.Name,
            found.Project.Description,
            found.Project.StartDate,
            found.Project.EndDate,
            found.Project.Status,
            found.CreatedByName,
            members,
            taskCounts);
      }

      private IQueryable<Project> VisibleProjects(Guid? userId)
      {
         var projects = _db.Projects.AsNoTracking();
         return userId is null
            ? projects
            : projects.Where(project => project.Members.Any(member => member.UserId == userId));
      }
   }
}
