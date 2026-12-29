using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Api.IntegrationTests
{
   public class TaskTests : ApiTest
   {
      public TaskTests(ApiFactory api) : base(api)
      {
      }

      [Fact]
      public async Task Create_Returns201WithLocation_AndDetails()   // US-3.1, US-3.2, US-3.8
      {
         var (manager, projectId, alice, _) = await Arrange();

         var response = await manager.PostAsJsonAsync(
            "/api/tasks",
            new { projectId, title = "Write tests", assignedToUserId = alice.Id, dueDate = "2099-12-24" });

         var created = await Read(response, HttpStatusCode.Created);
         Assert.Equal("ToDo", created.GetProperty("status").GetString());
         Assert.Equal("Medium", created.GetProperty("priority").GetString());
         var details = await Read(await manager.GetAsync(response.Headers.Location), HttpStatusCode.OK);
         Assert.Equal("Website", details.GetProperty("projectName").GetString());
         Assert.Equal("Alice Popescu", details.GetProperty("assigneeName").GetString());
         Assert.Equal("Paula Popescu", details.GetProperty("createdByName").GetString());
         Assert.Equal("2099-12-24", details.GetProperty("dueDate").GetString());
         Assert.Equal(0, details.GetProperty("comments").GetArrayLength());
      }

      [Fact]
      public async Task Create_WithInvalidFields_IsInvalid()   // AC-3.1.2, AC-3.1.3, §6.4
      {
         var (manager, projectId, _, _) = await Arrange();

         await AssertInvalid(await manager.PostAsJsonAsync("/api/tasks", new { projectId, title = "" }), "title");
         await AssertInvalid(await manager.PostAsJsonAsync("/api/tasks", new { projectId, title = "A", dueDate = "2020-01-01" }), "dueDate");
         await AssertInvalid(await manager.PostAsJsonAsync("/api/tasks", new { projectId, title = "A", priority = "Urgent" }), "priority");
         await AssertInvalid(await manager.PostAsJsonAsync("/api/tasks", new { title = "A" }), "projectId");
      }

      [Fact]
      public async Task Create_InArchivedProject_IsAConflict()   // AC-3.1.4, §6.4
      {
         var (manager, projectId, _, _) = await Arrange();
         var project = new { name = "Website", startDate = "2026-12-01", status = "Completed" };
         await manager.PutAsJsonAsync($"/api/projects/{projectId}", project);
         await manager.PatchAsync($"/api/projects/{projectId}/archive", null);

         await ReadProblem(await manager.PostAsJsonAsync("/api/tasks", new { projectId, title = "A" }), HttpStatusCode.Conflict);
      }

      [Fact]
      public async Task Update_WithTheLoadedVersion_Saves_AndAnOldVersionIsAConflict()   // AC-3.3.1, AC-3.3.3, AC-3.2.4
      {
         var (manager, projectId, alice, employee) = await Arrange();
         var url = await CreateTask(manager, projectId, "Write tests", alice.Id);
         var version = await Version(manager, url);

         Assert.Equal(HttpStatusCode.NoContent, (await manager.PutAsJsonAsync(url, Edit("First edit", version, alice.Id))).StatusCode);
         await ReadProblem(await manager.PutAsJsonAsync(url, Edit("Lost edit", version)), HttpStatusCode.Conflict);

         version = await Version(manager, url);
         await employee.PatchAsJsonAsync($"{url}/status", new { status = "InProgress" });
         await ReadProblem(await manager.PutAsJsonAsync(url, Edit("Lost edit", version)), HttpStatusCode.Conflict);

         Assert.Equal(HttpStatusCode.NoContent, (await manager.PutAsJsonAsync(url, Edit("Last edit", await Version(manager, url)))).StatusCode);
         var details = await Read(await manager.GetAsync(url), HttpStatusCode.OK);
         Assert.Equal("Last edit", details.GetProperty("title").GetString());
         Assert.Equal("InProgress", details.GetProperty("status").GetString());
         Assert.Equal(JsonValueKind.Null, details.GetProperty("assignedToUserId").ValueKind);
      }

      [Fact]
      public async Task Employee_CanOnlyChangeTheStatusOfTheirOwnTasks()   // AC-3.3.2, US-3.4, §4
      {
         var (manager, projectId, alice, employee) = await Arrange();
         var own = await CreateTask(manager, projectId, "Own", alice.Id);
         var other = await CreateTask(manager, projectId, "Other");

         Assert.Equal(HttpStatusCode.NoContent, (await employee.PatchAsJsonAsync($"{own}/status", new { status = "Done" })).StatusCode);
         Assert.NotEqual(
            JsonValueKind.Null,
            (await Read(await employee.GetAsync(own), HttpStatusCode.OK)).GetProperty("completedAt").ValueKind);

         await ReadProblem(await employee.PatchAsJsonAsync($"{other}/status", new { status = "Done" }), HttpStatusCode.Forbidden);
         await ReadProblem(await employee.PutAsJsonAsync(own, Edit("Mine", await Version(employee, own))), HttpStatusCode.Forbidden);
         await ReadProblem(await employee.DeleteAsync(own), HttpStatusCode.Forbidden);
         await ReadProblem(await employee.PostAsJsonAsync("/api/tasks", new { projectId, title = "A" }), HttpStatusCode.Forbidden);
         await AssertInvalid(await employee.PatchAsJsonAsync($"{own}/status", new { }), "status");
      }

      [Fact]
      public async Task NonMember_GetsNotFound()   // AC-3.1.5, AC-3.8.2
      {
         var (manager, projectId, _, _) = await Arrange();
         var url = await CreateTask(manager, projectId, "Write tests");
         var outsider = await SignInAs(UserRole.ProjectManager);

         await ReadProblem(await outsider.GetAsync(url), HttpStatusCode.NotFound);
         await ReadProblem(await outsider.DeleteAsync(url), HttpStatusCode.NotFound);
         await ReadProblem(await outsider.PostAsJsonAsync("/api/tasks", new { projectId, title = "A" }), HttpStatusCode.NotFound);
         Assert.Equal("", await Titles(outsider, "/api/tasks"));
      }

      [Fact]
      public async Task Delete_ArchivesTheTask()   // US-3.5
      {
         var (manager, projectId, _, _) = await Arrange();
         var url = await CreateTask(manager, projectId, "Write tests");

         Assert.Equal(HttpStatusCode.NoContent, (await manager.DeleteAsync(url)).StatusCode);

         Assert.Equal("", await Titles(manager, "/api/tasks"));
         Assert.True((await Read(await manager.GetAsync(url), HttpStatusCode.OK)).GetProperty("isArchived").GetBoolean());
         await ReadProblem(await manager.PatchAsJsonAsync($"{url}/status", new { status = "Done" }), HttpStatusCode.Conflict);
      }

      [Fact]
      public async Task MemberWithOpenTask_CannotBeRemovedUntilItIsDone()   // AC-2.4.4, BR-P12
      {
         var (manager, projectId, alice, employee) = await Arrange();
         var url = await CreateTask(manager, projectId, "Write tests", alice.Id);
         var member = $"/api/projects/{projectId}/members/{alice.Id}";

         await ReadProblem(await manager.DeleteAsync(member), HttpStatusCode.Conflict);
         await employee.PatchAsJsonAsync($"{url}/status", new { status = "Done" });

         Assert.Equal(HttpStatusCode.NoContent, (await manager.DeleteAsync(member)).StatusCode);
      }

      [Fact]
      public async Task SearchAndMyTasks_ReadTheirFiltersFromTheUrl()   // US-3.6, US-3.7
      {
         var (manager, projectId, alice, employee) = await Arrange();
         await CreateTask(manager, projectId, "Bravo", alice.Id, "2099-01-02");
         await CreateTask(manager, projectId, "Alpha", alice.Id, "2099-01-01");
         await CreateTask(manager, projectId, "Charlie");
         var done = await CreateTask(manager, projectId, "Delta", alice.Id);
         await employee.PatchAsJsonAsync($"{done}/status", new { status = "Done" });

         Assert.Equal("Delta,Charlie,Bravo,Alpha", await Titles(manager, "/api/tasks?sortBy=title&sortDirection=desc"));
         Assert.Equal("Alpha", await Titles(manager, $"/api/tasks?projectId={projectId}&dueBefore=2099-01-02&isOverdue=false"));
         Assert.Equal("Bravo", await Titles(manager, $"/api/tasks?assignedToUserId={alice.Id}&status=ToDo&priority=Medium&search=BRA"));
         Assert.Equal("Alpha,Bravo", await Titles(employee, "/api/dashboard/my-tasks"));
         Assert.Equal("Delta", await Titles(employee, "/api/dashboard/my-tasks?status=Done"));
         Assert.Equal("", await Titles(manager, "/api/dashboard/my-tasks"));
         await AssertInvalid(await manager.GetAsync("/api/tasks?sortBy=color"), "sortBy");
         await AssertInvalid(await manager.GetAsync("/api/tasks?dueBefore=soon"), "dueBefore");
      }

      /// <summary>
      /// A project of manager Paula with employee Alice as a member.
      /// </summary>
      private async Task<(HttpClient Manager, Guid ProjectId, User Alice, HttpClient Employee)> Arrange()
      {
         var manager = await SignIn(await AddUser(UserRole.ProjectManager, "Paula"));
         var alice = await AddUser(UserRole.Employee, "Alice");
         var project = await Read(
            await manager.PostAsJsonAsync("/api/projects", new { name = "Website", startDate = "2026-12-01" }),
            HttpStatusCode.Created);
         var projectId = project.GetProperty("id").GetGuid();
         await manager.PostAsJsonAsync($"/api/projects/{projectId}/members", new { userId = alice.Id });
         return (manager, projectId, alice, await SignIn(alice));
      }

      private static async Task<string> CreateTask(
         HttpClient client, Guid projectId, string title, Guid? assignedToUserId = null, string? dueDate = null)
      {
         var task = await Read(
            await client.PostAsJsonAsync("/api/tasks", new { projectId, title, assignedToUserId, dueDate }),
            HttpStatusCode.Created);
         return $"/api/tasks/{task.GetProperty("id").GetGuid()}";
      }

      private static async Task<string?> Version(HttpClient client, string url)
         => (await Read(await client.GetAsync(url), HttpStatusCode.OK)).GetProperty("updatedAt").GetString();

      private static object Edit(string title, string? updatedAt, Guid? assignedToUserId = null)
         => new { title, priority = "High", assignedToUserId, updatedAt };

      private static async Task<string> Titles(HttpClient client, string url)
      {
         var page = await Read(await client.GetAsync(url), HttpStatusCode.OK);
         return string.Join(",", page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("title").GetString()));
      }
   }
}
