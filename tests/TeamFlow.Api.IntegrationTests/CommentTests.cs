using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Api.IntegrationTests
{
   public class CommentTests : ApiTest
   {
      public CommentTests(ApiFactory api) : base(api)
      {
      }

      [Fact]
      public async Task Add_Returns201_AndTheThreadIsOldestFirst()   // US-4.1, US-4.2
      {
         var (manager, employee, task) = await Arrange();

         var response = await employee.PostAsJsonAsync($"{task}/comments", new { content = " First " });
         var created = await Read(response, HttpStatusCode.Created);
         await Add(manager, task, "Second");

         Assert.Equal("First", created.GetProperty("content").GetString());
         Assert.Equal("Alice Popescu", created.GetProperty("authorName").GetString());
         var thread = await Read(await employee.GetAsync(response.Headers.Location), HttpStatusCode.OK);
         Assert.Equal("First:True:True,Second:False:False", Describe(thread));
         Assert.Equal(JsonValueKind.Null, thread[0].GetProperty("updatedAt").ValueKind);
         var details = await Read(await manager.GetAsync(task), HttpStatusCode.OK);
         Assert.Equal("First:False:False,Second:True:True", Describe(details.GetProperty("comments")));
      }

      [Fact]
      public async Task AddAndEdit_WithInvalidContent_AreInvalid()   // AC-4.1.2
      {
         var (_, employee, task) = await Arrange();
         var comment = await Add(employee, task, "First");

         await AssertInvalid(await employee.PostAsJsonAsync($"{task}/comments", new { content = " " }), "content");
         await AssertInvalid(await employee.PostAsJsonAsync($"{task}/comments", new { }), "content");
         await AssertInvalid(await employee.PutAsJsonAsync(comment, new { content = new string('a', 2001) }), "content");
      }

      [Fact]
      public async Task EditAndDelete_FollowTheAuthorizationMatrix()   // US-4.3, §4
      {
         var (manager, employee, task) = await Arrange();
         var admin = await SignInAs(UserRole.Administrator);
         var first = await Add(employee, task, "First");
         var second = await Add(employee, task, "Second");

         Assert.Equal(HttpStatusCode.NoContent, (await employee.PutAsJsonAsync(first, new { content = "Edited" })).StatusCode);
         await ReadProblem(await manager.PutAsJsonAsync(first, new { content = "X" }), HttpStatusCode.Forbidden);
         await ReadProblem(await admin.PutAsJsonAsync(first, new { content = "X" }), HttpStatusCode.Forbidden);
         await ReadProblem(await manager.DeleteAsync(first), HttpStatusCode.Forbidden);
         Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync(second)).StatusCode);

         var thread = await Read(await admin.GetAsync($"{task}/comments"), HttpStatusCode.OK);
         Assert.Equal("Edited:False:True", Describe(thread));
         Assert.NotEqual(JsonValueKind.Null, thread[0].GetProperty("updatedAt").ValueKind);

         Assert.Equal(HttpStatusCode.NoContent, (await employee.DeleteAsync(first)).StatusCode);
         await ReadProblem(await employee.DeleteAsync(first), HttpStatusCode.NotFound);
      }

      [Fact]
      public async Task NonMember_GetsNotFound_AndAnonymousUnauthorized()   // §4, AC-API-1
      {
         var (_, employee, task) = await Arrange();
         var comment = await Add(employee, task, "First");
         var outsider = await SignInAs(UserRole.ProjectManager);

         await ReadProblem(await outsider.GetAsync($"{task}/comments"), HttpStatusCode.NotFound);
         await ReadProblem(await outsider.PostAsJsonAsync($"{task}/comments", new { content = "X" }), HttpStatusCode.NotFound);
         await ReadProblem(await outsider.PutAsJsonAsync(comment, new { content = "X" }), HttpStatusCode.NotFound);
         await ReadProblem(await outsider.DeleteAsync(comment), HttpStatusCode.NotFound);
         await ReadProblem(await Anonymous.GetAsync($"{task}/comments"), HttpStatusCode.Unauthorized);
      }

      [Fact]
      public async Task ArchivedTask_KeepsItsThreadReadOnly()   // AC-4.1.3, BR-C4
      {
         var (manager, employee, task) = await Arrange();
         var comment = await Add(employee, task, "First");
         await manager.DeleteAsync(task);

         await ReadProblem(await employee.PostAsJsonAsync($"{task}/comments", new { content = "X" }), HttpStatusCode.Conflict);
         await ReadProblem(await employee.PutAsJsonAsync(comment, new { content = "X" }), HttpStatusCode.Conflict);
         await ReadProblem(await employee.DeleteAsync(comment), HttpStatusCode.Conflict);
         Assert.Equal("First:False:False", Describe(await Read(await employee.GetAsync($"{task}/comments"), HttpStatusCode.OK)));
      }

      /// <summary>
      /// A task in a project of manager Paula, with employee Alice as a member.
      /// </summary>
      private async Task<(HttpClient Manager, HttpClient Employee, string TaskUrl)> Arrange()
      {
         var manager = await SignIn(await AddUser(UserRole.ProjectManager, "Paula"));
         var alice = await AddUser(UserRole.Employee, "Alice");
         var project = await Read(
            await manager.PostAsJsonAsync("/api/projects", new { name = "Website", startDate = "2026-12-01" }),
            HttpStatusCode.Created);
         var projectId = project.GetProperty("id").GetGuid();
         await manager.PostAsJsonAsync($"/api/projects/{projectId}/members", new { userId = alice.Id });
         var task = await Read(
            await manager.PostAsJsonAsync("/api/tasks", new { projectId, title = "Write tests" }),
            HttpStatusCode.Created);
         return (manager, await SignIn(alice), $"/api/tasks/{task.GetProperty("id").GetGuid()}");
      }

      private static async Task<string> Add(HttpClient client, string taskUrl, string content)
      {
         var comment = await Read(await client.PostAsJsonAsync($"{taskUrl}/comments", new { content }), HttpStatusCode.Created);
         return $"/api/comments/{comment.GetProperty("id").GetGuid()}";
      }

      private static string Describe(JsonElement comments)
         => string.Join(",", comments.EnumerateArray().Select(comment =>
            $"{comment.GetProperty("content").GetString()}:{comment.GetProperty("canEdit").GetBoolean()}:{comment.GetProperty("canDelete").GetBoolean()}"));
   }
}
