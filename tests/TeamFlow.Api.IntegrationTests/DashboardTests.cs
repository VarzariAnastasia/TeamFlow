using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;
using TeamFlow.Infrastructure.Persistence;

namespace TeamFlow.Api.IntegrationTests
{
   public class DashboardTests : ApiTest
   {
      public DashboardTests(ApiFactory api) : base(api)
      {
      }

      [Fact]
      public async Task Summary_And_OverdueTasks_ShowMyWork()   // US-5.1
      {
         var paula = await AddUser(UserRole.ProjectManager, "Paula");
         var alice = await AddUser(UserRole.Employee, "Alice");
         await AddTasks(paula, alice);
         var employee = await SignIn(alice);

         var summary = await Read(await employee.GetAsync("/api/dashboard/summary"), HttpStatusCode.OK);

         Assert.Equal(1, summary.GetProperty("activeProjectCount").GetInt32());
         Assert.Equal(11, summary.GetProperty("myOpenTaskCount").GetInt32());
         Assert.Equal(
            "ToDo:11,InProgress:0,InReview:0,Done:1",
            Join(summary.GetProperty("myTasksByStatus"), count => $"{count.GetProperty("status")}:{count.GetProperty("count")}"));
         Assert.Equal(
            "Website:Active:8",
            Join(summary.GetProperty("projects"), project =>
               $"{project.GetProperty("name")}:{project.GetProperty("status")}:{project.GetProperty("completionPercentage")}"));
         Assert.Equal(
            "Task 11,Task 10,Task 9,Task 8,Task 7,Task 6,Task 5,Task 4,Task 3,Task 2",
            Join(summary.GetProperty("recentlyUpdatedTasks"), Title));

         var overdue = await Read(await employee.GetAsync("/api/dashboard/overdue-tasks?pageSize=2"), HttpStatusCode.OK);
         Assert.Equal("Task 11,Task 10", Join(overdue.GetProperty("items"), Title));
         Assert.Equal(11, overdue.GetProperty("totalCount").GetInt32());
         Assert.True(overdue.GetProperty("items")[0].GetProperty("isOverdue").GetBoolean());
      }

      [Fact]
      public async Task Summary_WithoutAnyWork_IsEmpty()   // AC-5.1.3
      {
         var employee = await SignInAs(UserRole.Employee);

         var summary = await Read(await employee.GetAsync("/api/dashboard/summary"), HttpStatusCode.OK);

         Assert.Equal(0, summary.GetProperty("myOpenTaskCount").GetInt32());
         Assert.Equal(4, summary.GetProperty("myTasksByStatus").GetArrayLength());
         Assert.Equal(0, summary.GetProperty("projects").GetArrayLength());
      }

      [Fact]
      public async Task Dashboard_NeedsSignIn_AndValidPaging()   // AC-API-1, AC-PG-2
      {
         await ReadProblem(await Anonymous.GetAsync("/api/dashboard/summary"), HttpStatusCode.Unauthorized);
         await ReadProblem(await Anonymous.GetAsync("/api/dashboard/overdue-tasks"), HttpStatusCode.Unauthorized);
         await AssertInvalid(await (await SignInAs(UserRole.Employee)).GetAsync("/api/dashboard/overdue-tasks?pageSize=101"), "pageSize");
      }

      /// <summary>
      /// Alice has tasks 0 to 11: a higher number is more overdue and was updated later, and task 0 is done.
      /// Written to the database directly, because the API does not accept due dates in the past.
      /// </summary>
      private Task AddTasks(User manager, User assignee) => WithServices(async services =>
      {
         var now = DateTime.UtcNow;
         var created = now.AddDays(-30);
         var website = new Project("Website", null, created, null, manager.Id, created);
         website.ChangeStatus(ProjectStatus.Active, created);
         website.AddMember(assignee, created);
         var hidden = new Project("Hidden", null, created, null, manager.Id, created);
         hidden.ChangeStatus(ProjectStatus.Active, created);

         var db = services.GetRequiredService<TeamFlowDbContext>();
         db.AddRange(website, hidden, new TaskItem(hidden, "Hidden task", null, manager.Id, null, now));
         for (var i = 0; i < 12; i++)
         {
            var task = new TaskItem(website, $"Task {i}", null, manager.Id, null, created);
            var status = i == 0 ? TaskItemStatus.Done : TaskItemStatus.ToDo;
            var dueDate = DateOnly.FromDateTime(now).AddDays(-i - 1);
            task.Update(website, task.Title, null, assignee, status, TaskPriority.Medium, dueDate, created.AddHours(i));
            db.Add(task);
         }

         await db.SaveChangesAsync();
      });

      private static string? Title(JsonElement task) => task.GetProperty("title").GetString();

      private static string Join(JsonElement items, Func<JsonElement, string?> describe)
         => string.Join(",", items.EnumerateArray().Select(describe));
   }
}
