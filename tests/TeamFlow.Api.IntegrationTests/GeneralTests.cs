using System.Net;
using System.Text;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TeamFlow.Application.Abstractions;
using TeamFlow.Domain.Enums;
using TeamFlow.Infrastructure;
using TeamFlow.Infrastructure.Persistence;

namespace TeamFlow.Api.IntegrationTests
{
   public class GeneralTests : ApiTest
   {
      public GeneralTests(ApiFactory api) : base(api)
      {
      }

      [Fact]
      public async Task UnexpectedError_Returns500WithoutTheExceptionMessage()   // §6.1, AC-API-3
      {
         var client = await SignInAs(UserRole.Administrator);
         await using var broken = Api.WithWebHostBuilder(host => host.ConfigureTestServices(services =>
            services.AddScoped<IProjectReader, BrokenReader>()));
         var brokenClient = broken.CreateClient();
         brokenClient.DefaultRequestHeaders.Authorization = client.DefaultRequestHeaders.Authorization;

         var problem = await ReadProblem(await brokenClient.GetAsync("/api/projects"), HttpStatusCode.InternalServerError);

         Assert.DoesNotContain(BrokenReader.Secret, problem.ToString());
         Assert.DoesNotContain("BrokenReader", problem.ToString());
      }

      [Fact]
      public async Task UnknownUrl_IsNotFound()
      {
         var client = await SignInAs(UserRole.Administrator);

         await ReadProblem(await client.GetAsync("/api/unknown"), HttpStatusCode.NotFound);
         await ReadProblem(await client.GetAsync("/api/projects/99999"), HttpStatusCode.NotFound);
      }

      [Fact]
      public async Task OpenApiDescription_IsNotPublishedOutsideDevelopment()   // AC-API-1
      {
         var client = await SignInAs(UserRole.Administrator);

         await ReadProblem(await client.GetAsync("/openapi/v1.json"), HttpStatusCode.NotFound);
      }

      [Fact]
      public async Task MalformedJson_Is400WithoutInternalTypeNames()
      {
         var response = await Anonymous.PostAsync(
            "/api/auth/login",
            new StringContent("{ \"email\": 5, ", Encoding.UTF8, "application/json"));

         var problem = await ReadProblem(response, HttpStatusCode.BadRequest);
         Assert.DoesNotContain("TeamFlow", problem.ToString());
         Assert.DoesNotContain("System.", problem.ToString());
      }

      [Theory]
      [InlineData(ApiFactory.FrontendOrigin, true)]
      [InlineData("http://evil.test", false)]
      public async Task Cors_AllowsOnlyTheFrontend(string origin, bool allowed)   // AC-API-6
      {
         var request = new HttpRequestMessage(HttpMethod.Options, "/api/projects");
         request.Headers.Add("Origin", origin);
         request.Headers.Add("Access-Control-Request-Method", "GET");
         request.Headers.Add("Access-Control-Request-Headers", "authorization");

         var response = await Anonymous.SendAsync(request);

         Assert.Equal(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
      }

      [Fact]
      public async Task DevelopmentSeed_AddsTheDocumentedDataOnce()   // §8
      {
         await Api.Services.PrepareDevelopmentDatabaseAsync(Password);
         await Api.Services.PrepareDevelopmentDatabaseAsync(Password);

         await WithServices(async services =>
         {
            var db = services.GetRequiredService<TeamFlowDbContext>();
            Assert.Equal(5, await db.Users.CountAsync());
            Assert.Equal("carol@teamflow.local", (await db.Users.SingleAsync(user => !user.IsActive)).Email);
            Assert.Equal(31, await db.Tasks.CountAsync());

            var tasks = await db.Tasks.ToListAsync();
            Assert.Contains(tasks, task => task.IsOverdue(DateTime.UtcNow));

            var reader = services.GetRequiredService<IProjectReader>();
            var bob = await db.Users.SingleAsync(user => user.Email == "bob@teamflow.local");
            var projects = await reader.SearchAsync(
               new ProjectSearchCriteria(null, Enum.GetValues<ProjectStatus>(), bob.Id, 1, 20));
            Assert.Equal(["Q3 Reporting", "Website Redesign"], projects.Items.Select(project => project.Name));
            Assert.Equal(ProjectStatus.Completed, projects.Items[0].Status);
            Assert.Equal(projects.Items[0].TaskCount, projects.Items[0].DoneTaskCount);
            Assert.Equal(25, projects.Items[1].TaskCount);
         });
         await Read(await Login("admin@teamflow.local", Password), HttpStatusCode.OK);
      }

      private sealed class BrokenReader : IProjectReader
      {
         public const string Secret = "secret database details";

         public Task<ProjectSearchPage> SearchAsync(ProjectSearchCriteria criteria, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException(Secret);

         public Task<ProjectDetails?> GetDetailsAsync(Guid projectId, Guid? visibleToUserId, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException(Secret);
      }
   }
}
