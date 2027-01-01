using Microsoft.EntityFrameworkCore;
using TeamFlow.Domain.Entities;

namespace TeamFlow.Infrastructure.Persistence.Repositories
{
   /// <summary>
   /// What a user may see (AC-2.5.1, AC-3.6.3): the projects they are a member of, with their tasks. A null user sees everything.
   /// </summary>
   internal static class VisibilityQueries
   {
      public static IQueryable<Project> VisibleProjects(this TeamFlowDbContext db, Guid? userId)
      {
         var projects = db.Projects.AsNoTracking();
         return userId is null
            ? projects
            : projects.Where(project => project.Members.Any(member => member.UserId == userId));
      }

      public static IQueryable<TaskItem> VisibleTasks(this TeamFlowDbContext db, Guid? userId)
      {
         var tasks = db.Tasks.AsNoTracking();
         return userId is null
            ? tasks
            : tasks.Where(task => db.Set<ProjectMember>()
               .Any(member => member.ProjectId == task.ProjectId && member.UserId == userId));
      }
   }
}
