using TeamFlow.Application.Abstractions;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.UnitTests.Fakes
{
   public sealed class InMemoryProjectReader : IProjectReader
   {
      private readonly InMemoryProjectRepository _projects;
      private readonly InMemoryUserRepository _users;
      private readonly InMemoryTaskRepository _tasks;

      public InMemoryProjectReader(InMemoryProjectRepository projects, InMemoryUserRepository users, InMemoryTaskRepository tasks)
      {
         _projects = projects;
         _users = users;
         _tasks = tasks;
      }

      public Task<ProjectSearchPage> SearchAsync(ProjectSearchCriteria criteria, CancellationToken cancellationToken = default)
      {
         var matches = _projects.Projects
            .Where(project => IsVisible(project, criteria.VisibleToUserId))
            .Where(project => criteria.Statuses.Contains(project.Status))
            .Where(project => criteria.Search is null
               || project.Name.Contains(criteria.Search, StringComparison.OrdinalIgnoreCase))
            .OrderBy(project => project.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(project => project.Id)
            .ToList();

         var items = matches
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .Select(project =>
            {
               var tasks = ActiveTasks(project.Id);
               return new ProjectSummary(
                  project.Id,
                  project.Name,
                  project.Status,
                  project.StartDate,
                  project.EndDate,
                  project.Members.Count,
                  tasks.Count,
                  tasks.Count(task => task.Status == TaskItemStatus.Done));
            })
            .ToList();

         return Task.FromResult(new ProjectSearchPage(items, matches.Count));
      }

      public async Task<ProjectDetails?> GetDetailsAsync(Guid projectId, Guid? visibleToUserId, CancellationToken cancellationToken = default)
      {
         var project = await _projects.GetByIdAsync(projectId, cancellationToken);
         if (project is null || !IsVisible(project, visibleToUserId))
         {
            return null;
         }

         var members = new List<ProjectMemberSummary>();
         foreach (var member in project.Members)
         {
            var user = await GetUserAsync(member.UserId);
            members.Add(new ProjectMemberSummary(user.Id, user.FullName, user.Role));
         }

         return new ProjectDetails(
            project.Id,
            project.Name,
            project.Description,
            project.StartDate,
            project.EndDate,
            project.Status,
            (await GetUserAsync(project.CreatedByUserId)).FullName,
            members.OrderBy(member => member.Name, StringComparer.OrdinalIgnoreCase).ToList(),
            ActiveTasks(project.Id).GroupBy(task => task.Status).ToDictionary(group => group.Key, group => group.Count()));
      }

      private static bool IsVisible(Project project, Guid? userId)
         => userId is null || project.IsMember(userId.Value);

      private List<TaskItem> ActiveTasks(Guid projectId)
         => _tasks.Tasks.Where(task => task.ProjectId == projectId && !task.IsArchived).ToList();

      private async Task<User> GetUserAsync(Guid userId)
         => await _users.GetByIdAsync(userId)
            ?? throw new InvalidOperationException($"Add user '{userId}' to the user repository first.");
   }
}
