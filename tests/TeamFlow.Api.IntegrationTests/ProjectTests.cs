using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Api.IntegrationTests
{
   public class ProjectTests : ApiTest
   {
      public ProjectTests(ApiFactory api) : base(api)
      {
      }

      [Fact]
      public async Task Create_Returns201WithLocation_AndCreatorIsMember()   // AC-2.1.1, AC-2.6.1
      {
         var manager = await SignInAs(UserRole.ProjectManager);

         var response = await manager.PostAsJsonAsync("/api/projects", new { name = "Website", startDate = "2026-12-01" });

         var created = await Read(response, HttpStatusCode.Created);
         Assert.Equal("Planned", created.GetProperty("status").GetString());
         var details = await Read(await manager.GetAsync(response.Headers.Location), HttpStatusCode.OK);
         Assert.Equal("Website", details.GetProperty("name").GetString());
         Assert.Equal("Ana Popescu", Assert.Single(details.GetProperty("members").EnumerateArray()).GetProperty("name").GetString());
         Assert.Equal(4, details.GetProperty("taskCounts").GetArrayLength());
      }

      [Fact]
      public async Task Create_WithInvalidFields_IsInvalid()   // AC-2.1.2, AC-2.1.3
      {
         var manager = await SignInAs(UserRole.ProjectManager);

         await AssertInvalid(await manager.PostAsJsonAsync("/api/projects", new { name = " ", startDate = "2026-12-01" }), "name");
         await AssertInvalid(
            await manager.PostAsJsonAsync("/api/projects", new { name = "Website", startDate = "2026-12-01", endDate = "2026-11-01" }),
            "endDate");
         await AssertInvalid(await manager.PostAsJsonAsync("/api/projects", new { name = "Website", startDate = "soon" }), "startDate");
      }

      [Fact]
      public async Task Create_AsEmployee_IsForbidden()   // AC-2.1.4
      {
         var employee = await SignInAs(UserRole.Employee);

         await ReadProblem(
            await employee.PostAsJsonAsync("/api/projects", new { name = "Website", startDate = "2026-12-01" }),
            HttpStatusCode.Forbidden);
      }

      [Fact]
      public async Task NonMember_GetsNotFound_AndEmployeeMemberCannotEdit()   // §4, AC-2.2.2, AC-2.6.2
      {
         var manager = await SignInAs(UserRole.ProjectManager);
         var url = await CreateProject(manager);
         var outsider = await SignInAs(UserRole.ProjectManager);
         var alice = await AddUser(UserRole.Employee, "Alice");
         var employee = await SignIn(alice);
         Assert.Equal(HttpStatusCode.NoContent, (await AddMember(manager, url, alice.Id)).StatusCode);

         await ReadProblem(await outsider.GetAsync(url), HttpStatusCode.NotFound);
         await ReadProblem(await outsider.PutAsJsonAsync(url, Update("Active")), HttpStatusCode.NotFound);
         await Read(await employee.GetAsync(url), HttpStatusCode.OK);
         await ReadProblem(await employee.PutAsJsonAsync(url, Update("Active")), HttpStatusCode.Forbidden);
      }

      [Fact]
      public async Task UpdateThenArchive_FollowsTheStatusRules()   // US-2.2, US-2.3
      {
         var manager = await SignInAs(UserRole.ProjectManager);
         var url = await CreateProject(manager);

         var early = await ReadProblem(await manager.PatchAsync($"{url}/archive", null), HttpStatusCode.Conflict);
         Assert.Contains("completed", early.GetProperty("detail").GetString());
         await ReadProblem(await manager.PutAsJsonAsync(url, Update("Archived")), HttpStatusCode.Conflict);

         Assert.Equal(HttpStatusCode.NoContent, (await manager.PutAsJsonAsync(url, Update("Completed"))).StatusCode);
         Assert.Equal(HttpStatusCode.NoContent, (await manager.PatchAsync($"{url}/archive", null)).StatusCode);
         await ReadProblem(await manager.PutAsJsonAsync(url, Update("Active")), HttpStatusCode.Conflict);

         var details = await Read(await manager.GetAsync(url), HttpStatusCode.OK);
         Assert.Equal("Archived", details.GetProperty("status").GetString());
         Assert.Equal("Website v2", details.GetProperty("name").GetString());
      }

      [Fact]
      public async Task Update_WithoutStatus_IsInvalid()   // must not silently go back to Planned
      {
         var manager = await SignInAs(UserRole.ProjectManager);
         var url = await CreateProject(manager);

         await AssertInvalid(await manager.PutAsJsonAsync(url, new { name = "Website", startDate = "2026-12-01" }), "status");
      }

      [Fact]
      public async Task Members_CanBeAddedAndRemoved()   // US-2.4
      {
         var paula = await AddUser(UserRole.ProjectManager, "Paula");
         var manager = await SignIn(paula);
         var url = await CreateProject(manager);
         var alice = await AddUser(UserRole.Employee, "Alice");

         Assert.Equal(HttpStatusCode.NoContent, (await AddMember(manager, url, alice.Id)).StatusCode);
         await ReadProblem(await AddMember(manager, url, alice.Id), HttpStatusCode.Conflict);
         await ReadProblem(await AddMember(manager, url, Guid.NewGuid()), HttpStatusCode.NotFound);
         await AssertInvalid(await manager.PostAsJsonAsync($"{url}/members", new { }), "userId");

         Assert.Equal(HttpStatusCode.NoContent, (await manager.DeleteAsync($"{url}/members/{alice.Id}")).StatusCode);
         await ReadProblem(await manager.DeleteAsync($"{url}/members/{alice.Id}"), HttpStatusCode.NotFound);
         await ReadProblem(await manager.DeleteAsync($"{url}/members/{paula.Id}"), HttpStatusCode.Conflict);
      }

      [Fact]
      public async Task Search_FiltersPagesAndValidates()   // US-2.5, §5.6
      {
         var manager = await SignInAs(UserRole.ProjectManager);
         var other = await SignInAs(UserRole.ProjectManager);
         await CreateProject(other, "Other");
         var url = await CreateProject(manager, "Website");
         await CreateProject(manager, "Mobile");
         await manager.PutAsJsonAsync(url, Update("Active"));

         Assert.Equal(["Mobile", "Website v2"], await Names(manager, "/api/projects"));
         Assert.Equal(["Website v2"], await Names(manager, "/api/projects?status=Active"));
         Assert.Equal(["Mobile"], await Names(manager, "/api/projects?search=MOB"));
         Assert.Equal(["Website v2"], await Names(manager, "/api/projects?page=2&pageSize=1"));
         await AssertInvalid(await manager.GetAsync("/api/projects?pageSize=101"), "pageSize");
         await AssertInvalid(await manager.GetAsync("/api/projects?status=Unknown"), "status");
      }

      private static object Update(string status) => new { name = "Website v2", startDate = "2026-12-01", status };

      private static Task<HttpResponseMessage> AddMember(HttpClient client, string projectUrl, Guid userId)
         => client.PostAsJsonAsync($"{projectUrl}/members", new { userId });

      private static async Task<string> CreateProject(HttpClient client, string name = "Website")
      {
         var created = await Read(
            await client.PostAsJsonAsync("/api/projects", new { name, startDate = "2026-12-01" }),
            HttpStatusCode.Created);
         return $"/api/projects/{created.GetProperty("id").GetGuid()}";
      }

      private static async Task<IEnumerable<string?>> Names(HttpClient client, string url)
      {
         JsonElement page = await Read(await client.GetAsync(url), HttpStatusCode.OK);
         return page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("name").GetString());
      }
   }
}
