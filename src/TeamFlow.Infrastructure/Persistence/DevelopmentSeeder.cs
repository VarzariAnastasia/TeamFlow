using Microsoft.EntityFrameworkCore;
using TeamFlow.Application.Abstractions;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Infrastructure.Persistence
{
   /// <summary>
   /// The development users, projects and tasks of §8. Does nothing when the database already has users.
   /// </summary>
   internal sealed class DevelopmentSeeder
   {
      private const int WebsiteTaskCount = 25;
      private const int ReportingTaskCount = 6;

      private readonly TeamFlowDbContext _db;
      private readonly IUserCredentials _credentials;
      private readonly TimeProvider _clock;

      public DevelopmentSeeder(TeamFlowDbContext db, IUserCredentials credentials, TimeProvider clock)
      {
         _db = db;
         _credentials = credentials;
         _clock = clock;
      }

      public async Task SeedAsync(string password)
      {
         if (await _db.Users.AnyAsync())
         {
            return;
         }

         var now = _clock.GetUtcNow().UtcDateTime;
         var created = now.AddDays(-30);

         AddUser("Admin", "TeamFlow", "admin", UserRole.Administrator);
         var manager = AddUser("Paula", "Manager", "pm", UserRole.ProjectManager);
         var alice = AddUser("Alice", "Employee", "alice", UserRole.Employee);
         var bob = AddUser("Bob", "Employee", "bob", UserRole.Employee);
         AddUser("Carol", "Employee", "carol", UserRole.Employee).DeactivateUser();

         var website = new Project(
            "Website Redesign", "New look for the company website.", created.Date, created.Date.AddDays(90), manager.Id, created);
         website.AddMember(alice, created);
         website.AddMember(bob, created);
         website.ChangeStatus(ProjectStatus.Active, created);

         var reporting = new Project(
            "Q3 Reporting", "Quarterly report.", created.Date, created.Date.AddDays(25), manager.Id, created);
         reporting.AddMember(bob, created);
         reporting.ChangeStatus(ProjectStatus.Completed, now.AddDays(-2));

         _db.Projects.AddRange(website, reporting);

         var statuses = Enum.GetValues<TaskItemStatus>();
         var priorities = Enum.GetValues<TaskPriority>();
         User?[] assignees = [alice, bob, manager, null, alice];
         for (var i = 0; i < WebsiteTaskCount; i++)
         {
            // Due from 12 days ago to 12 days ahead, so some open tasks are overdue.
            AddTask(
               website,
               $"Website task {i + 1}",
               assignees[i % assignees.Length],
               statuses[i % statuses.Length],
               priorities[i / statuses.Length % priorities.Length],
               DateOnly.FromDateTime(now).AddDays(i - 12),
               now.AddHours(-i));
         }

         for (var i = 0; i < ReportingTaskCount; i++)
         {
            AddTask(
               reporting,
               $"Report section {i + 1}",
               i % 2 == 0 ? bob : manager,
               TaskItemStatus.Done,
               TaskPriority.Medium,
               DateOnly.FromDateTime(now).AddDays(-5),
               now.AddDays(-6));
         }

         await _db.SaveChangesAsync();

         User AddUser(string firstName, string lastName, string account, UserRole role)
         {
            var user = new User(firstName, lastName, $"{account}@teamflow.local", role, created);
            _db.Users.Add(user);
            _credentials.Add(user.Id, password);
            return user;
         }

         void AddTask(
            Project project, string title, User? assignee, TaskItemStatus status, TaskPriority priority, DateOnly dueDate, DateTime updated)
         {
            var task = new TaskItem(project, title, null, manager.Id, dueDate, created);
            task.Update(project, title, null, assignee, status, priority, dueDate, updated);
            _db.Tasks.Add(task);
         }
      }
   }
}
