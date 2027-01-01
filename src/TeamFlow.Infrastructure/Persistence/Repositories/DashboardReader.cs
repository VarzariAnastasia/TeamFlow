using Microsoft.EntityFrameworkCore;
using TeamFlow.Application.Abstractions;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Infrastructure.Persistence.Repositories
{
   internal sealed class DashboardReader : IDashboardReader
   {
      private readonly TeamFlowDbContext _db;

      public DashboardReader(TeamFlowDbContext db)
      {
         _db = db;
      }

      public async Task<DashboardCounts> GetCountsAsync(Guid userId, Guid? visibleToUserId, CancellationToken cancellationToken = default)
      {
         var activeProjectCount = await _db.VisibleProjects(visibleToUserId)
            .CountAsync(project => project.Status == ProjectStatus.Active, cancellationToken);

         var assignedTaskCounts = await _db.VisibleTasks(visibleToUserId)
            .Where(task => task.AssignedToUserId == userId && !task.IsArchived)
            .GroupBy(task => task.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Status, group => group.Count, cancellationToken);

         var projects = await _db.VisibleProjects(visibleToUserId)
            .Where(project => project.Status != ProjectStatus.Archived)
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .Select(project => new ProjectProgress(
               project.Id,
               project.Name,
               project.Status,
               _db.Tasks.Count(task => task.ProjectId == project.Id && !task.IsArchived),
               _db.Tasks.Count(task => task.ProjectId == project.Id && !task.IsArchived && task.Status == TaskItemStatus.Done)))
            .ToListAsync(cancellationToken);

         return new DashboardCounts(activeProjectCount, assignedTaskCounts, projects);
      }
   }
}
