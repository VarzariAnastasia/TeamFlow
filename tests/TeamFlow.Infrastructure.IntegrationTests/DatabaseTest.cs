using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;
using TeamFlow.Infrastructure.Persistence;

namespace TeamFlow.Infrastructure.IntegrationTests
{
   /// <summary>
   /// Every test starts with empty tables.
   /// </summary>
   [Collection(DatabaseCollection.Name)]
   public abstract class DatabaseTest : IAsyncLifetime
   {
      protected static readonly DateTime Now = new(2026, 11, 23, 10, 0, 0, DateTimeKind.Utc);
      protected static readonly DateTime Start = new(2026, 12, 1);

      private readonly DatabaseFixture _database;
      private readonly List<IServiceScope> _scopes = new();

      protected DatabaseTest(DatabaseFixture database)
      {
         _database = database;
      }

      public async Task InitializeAsync()
      {
         var db = NewScope<TeamFlowDbContext>();
         await db.Comments.ExecuteDeleteAsync();
         await db.Tasks.ExecuteDeleteAsync();
         await db.Projects.ExecuteDeleteAsync();
         await db.Users.ExecuteDeleteAsync();
      }

      public Task DisposeAsync()
      {
         _scopes.ForEach(scope => scope.Dispose());
         return Task.CompletedTask;
      }

      /// <summary>
      /// Resolves the service with a fresh DbContext, so nothing comes from an earlier context's memory.
      /// </summary>
      protected T NewScope<T>() where T : notnull
      {
         var scope = _database.CreateScope();
         _scopes.Add(scope);
         return scope.ServiceProvider.GetRequiredService<T>();
      }

      protected async Task Save(params object[] entities)
      {
         var db = NewScope<TeamFlowDbContext>();
         db.AddRange(entities);
         await db.SaveChangesAsync();
      }

      protected static User NewUser(string firstName, string lastName = "Popescu", UserRole role = UserRole.Employee)
         => new(firstName, lastName, $"{firstName}.{lastName}@example.com", role, Now);

      protected static Project NewProject(User creator, string name = "Website", ProjectStatus status = ProjectStatus.Planned)
      {
         var project = new Project(name, "Description", Start, Start.AddDays(30), creator.Id, Now);
         if (status == ProjectStatus.Archived)
         {
            project.ChangeStatus(ProjectStatus.Completed, Now);
            project.Archive(Now);
         }
         else
         {
            project.ChangeStatus(status, Now);
         }

         return project;
      }

      protected static TaskItem NewTask(
         Project project,
         TaskItemStatus status = TaskItemStatus.ToDo,
         User? assignee = null,
         bool archived = false)
      {
         var task = new TaskItem(project, "Write tests", null, project.CreatedByUserId, new DateOnly(2026, 12, 24), Now);
         if (assignee is not null)
         {
            task.AssignToUser(project, assignee, Now);
         }

         task.ChangeStatus(project, status, Now);
         if (archived)
         {
            task.ArchiveTask(project, Now);
         }

         return task;
      }
   }
}
