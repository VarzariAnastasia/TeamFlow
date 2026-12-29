using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TeamFlow.Application.Abstractions;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;
using TeamFlow.Infrastructure.Persistence;

namespace TeamFlow.Api.IntegrationTests
{
   /// <summary>
   /// Every test starts with empty tables.
   /// </summary>
   [Collection(ApiCollection.Name)]
   public abstract class ApiTest : IAsyncLifetime
   {
      protected const string Password = "initial-password";

      protected ApiTest(ApiFactory api)
      {
         Api = api;
         Anonymous = api.CreateClient();
      }

      protected ApiFactory Api { get; }

      protected HttpClient Anonymous { get; }

      public Task InitializeAsync() => WithServices(async services =>
      {
         var db = services.GetRequiredService<TeamFlowDbContext>();
         await db.Comments.ExecuteDeleteAsync();
         await db.Tasks.ExecuteDeleteAsync();
         await db.Projects.ExecuteDeleteAsync();
         await db.Users.ExecuteDeleteAsync();
      });

      public Task DisposeAsync() => Task.CompletedTask;

      protected async Task WithServices(Func<IServiceProvider, Task> action)
      {
         await using var scope = Api.Services.CreateAsyncScope();
         await action(scope.ServiceProvider);
      }

      protected async Task<User> AddUser(UserRole role, string firstName = "Ana")
      {
         var user = new User(firstName, "Popescu", $"{firstName}.{Guid.NewGuid():N}@example.com", role, DateTime.UtcNow);
         await WithServices(async services =>
         {
            var users = services.GetRequiredService<IUserRepository>();
            await users.AddAsync(user);
            services.GetRequiredService<IUserCredentials>().Add(user.Id, Password);
            await users.SaveChangesAsync();
         });
         return user;
      }

      protected Task ChangeUser(Guid id, Action<User> change) => WithServices(async services =>
      {
         var users = services.GetRequiredService<IUserRepository>();
         change((await users.GetByIdAsync(id))!);
         await users.SaveChangesAsync();
      });

      protected Task<HttpResponseMessage> Login(string email, string password)
         => Anonymous.PostAsJsonAsync("/api/auth/login", new { email, password });

      protected async Task<HttpClient> SignIn(User user)
      {
         var body = await Read(await Login(user.Email, Password), HttpStatusCode.OK);
         return WithToken(body.GetProperty("accessToken").GetString()!);
      }

      protected async Task<HttpClient> SignInAs(UserRole role) => await SignIn(await AddUser(role));

      protected HttpClient WithToken(string token)
      {
         var client = Api.CreateClient();
         client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
         return client;
      }

      protected static async Task<JsonElement> Read(HttpResponseMessage response, HttpStatusCode expected)
      {
         var text = await response.Content.ReadAsStringAsync();
         Assert.True(expected == response.StatusCode, $"Expected {expected}, got {response.StatusCode}: {text}");
         return JsonDocument.Parse(text).RootElement;
      }

      /// <summary>
      /// AC-API-2, AC-API-3. Every error has the same format, with a trace id.
      /// </summary>
      protected static async Task<JsonElement> ReadProblem(HttpResponseMessage response, HttpStatusCode expected)
      {
         var problem = await Read(response, expected);
         Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
         Assert.Equal((int)expected, problem.GetProperty("status").GetInt32());
         Assert.NotEmpty(problem.GetProperty("title").GetString()!);
         Assert.NotEmpty(problem.GetProperty("traceId").GetString()!);
         return problem;
      }

      protected static async Task AssertInvalid(HttpResponseMessage response, string field)
      {
         var problem = await ReadProblem(response, HttpStatusCode.BadRequest);
         Assert.True(problem.GetProperty("errors").TryGetProperty(field, out var messages), $"No error for {field}: {problem}");
         Assert.NotEqual(0, messages.GetArrayLength());
      }
   }
}
