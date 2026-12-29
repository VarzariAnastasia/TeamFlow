using System.Net;
using System.Net.Http.Json;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Api.IntegrationTests
{
   public class UserTests : ApiTest
   {
      public UserTests(ApiFactory api) : base(api)
      {
      }

      [Fact]
      public async Task Create_Returns201WithLocation_AndTheUserCanSignIn()   // US-1.1, AC-1.4.4
      {
         var admin = await SignInAs(UserRole.Administrator);

         var response = await admin.PostAsJsonAsync("/api/users", NewUser());

         var created = await Read(response, HttpStatusCode.Created);
         Assert.Equal("Employee", created.GetProperty("role").GetString());
         Assert.DoesNotContain(created.EnumerateObject(), property => property.Name.Contains("password", StringComparison.OrdinalIgnoreCase));
         var loaded = await Read(await admin.GetAsync(response.Headers.Location), HttpStatusCode.OK);
         Assert.Equal(created.GetProperty("id").GetGuid(), loaded.GetProperty("id").GetGuid());
         await Read(await Login("bob@example.com", Password), HttpStatusCode.OK);
      }

      [Theory]
      [InlineData("Administrators")]
      [InlineData(0)]
      [InlineData(null)]
      public async Task Create_WithUnknownNumericOrMissingRole_IsInvalid(object? role)   // must never create an administrator
      {
         var admin = await SignInAs(UserRole.Administrator);

         await AssertInvalid(await admin.PostAsJsonAsync("/api/users", NewUserWithRole(role)), "role");
      }

      [Fact]
      public async Task Create_WithInvalidFields_ReturnsAnErrorPerField()   // AC-1.1.3
      {
         var admin = await SignInAs(UserRole.Administrator);

         var problem = await ReadProblem(
            await admin.PostAsJsonAsync("/api/users", new { email = "not-an-email", role = "Employee", password = "short" }),
            HttpStatusCode.BadRequest);

         Assert.Equal(
            ["email", "firstName", "lastName", "password"],
            problem.GetProperty("errors").EnumerateObject().Select(error => error.Name).Order());
      }

      [Fact]
      public async Task Create_WithExistingEmail_IsInvalid()   // AC-1.1.2
      {
         var admin = await SignInAs(UserRole.Administrator);
         await Read(await admin.PostAsJsonAsync("/api/users", NewUser()), HttpStatusCode.Created);

         await AssertInvalid(await admin.PostAsJsonAsync("/api/users", NewUser(email: "BOB@example.com")), "email");
      }

      [Fact]
      public async Task Employee_CannotManageOrListUsers()   // AC-1.1.4
      {
         var employee = await SignInAs(UserRole.Employee);

         await ReadProblem(await employee.PostAsJsonAsync("/api/users", NewUser()), HttpStatusCode.Forbidden);
         await ReadProblem(await employee.GetAsync("/api/users"), HttpStatusCode.Forbidden);
      }

      [Fact]
      public async Task Update_Returns204_AndSaves()   // AC-1.2.1, AC-1.2.3
      {
         var admin = await SignInAs(UserRole.Administrator);
         var user = await AddUser(UserRole.Employee);
         var body = new { firstName = "Maria", lastName = "Ionescu", email = "maria@example.com", role = "ProjectManager" };

         var response = await admin.PutAsJsonAsync($"/api/users/{user.Id}", body);

         Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
         var loaded = await Read(await admin.GetAsync($"/api/users/{user.Id}"), HttpStatusCode.OK);
         Assert.Equal("Maria", loaded.GetProperty("firstName").GetString());
         Assert.Equal("ProjectManager", loaded.GetProperty("role").GetString());
         await ReadProblem(await admin.PutAsJsonAsync($"/api/users/{Guid.NewGuid()}", body with { email = "x@example.com" }), HttpStatusCode.NotFound);
      }

      [Fact]
      public async Task Deactivate_Returns204_ButNotForYourself()   // AC-1.3.1, AC-1.3.2
      {
         var administrator = await AddUser(UserRole.Administrator);
         var admin = await SignIn(administrator);
         var user = await AddUser(UserRole.Employee);

         Assert.Equal(HttpStatusCode.NoContent, (await admin.PatchAsync($"/api/users/{user.Id}/deactivate", null)).StatusCode);
         await ReadProblem(await Login(user.Email, Password), HttpStatusCode.Unauthorized);

         var problem = await ReadProblem(
            await admin.PatchAsync($"/api/users/{administrator.Id}/deactivate", null),
            HttpStatusCode.Conflict);
         Assert.Contains("own account", problem.GetProperty("detail").GetString());
      }

      [Fact]
      public async Task Search_FiltersAndPages()   // US-1.4, AC-PG-1 to AC-PG-3
      {
         var admin = await SignInAs(UserRole.Administrator);
         await AddUser(UserRole.Employee, "Bob");
         var inactive = await AddUser(UserRole.Employee, "Bogdan");
         await ChangeUser(inactive.Id, user => user.DeactivateUser());

         var found = await Read(await admin.GetAsync("/api/users?search=bo&isActive=true"), HttpStatusCode.OK);
         var paged = await Read(await admin.GetAsync("/api/users?page=2&pageSize=2"), HttpStatusCode.OK);

         Assert.Equal("Bob", Assert.Single(found.GetProperty("items").EnumerateArray()).GetProperty("firstName").GetString());
         Assert.Equal(1, found.GetProperty("page").GetInt32());
         Assert.Equal(20, found.GetProperty("pageSize").GetInt32());
         Assert.Equal(1, paged.GetProperty("items").GetArrayLength());
         Assert.Equal(3, paged.GetProperty("totalCount").GetInt32());
         Assert.Equal(2, paged.GetProperty("totalPages").GetInt32());
      }

      private static object NewUser(string email = "bob@example.com") => NewUserWithRole("Employee", email);

      private static object NewUserWithRole(object? role, string email = "bob@example.com")
         => new { firstName = "Bob", lastName = "Ionescu", email, role, password = Password };
   }
}
