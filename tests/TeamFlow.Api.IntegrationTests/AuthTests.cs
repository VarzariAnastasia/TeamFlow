using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TeamFlow.Api.Auth;
using TeamFlow.Domain.Enums;
using TeamFlow.Infrastructure.Persistence;

namespace TeamFlow.Api.IntegrationTests
{
   public class AuthTests : ApiTest
   {
      public AuthTests(ApiFactory api) : base(api)
      {
      }

      [Fact]
      public async Task Login_ReturnsTokenAndProfile_AndTheTokenWorks()   // AC-6.1.1, AC-6.2.1, AC-API-5
      {
         var user = await AddUser(UserRole.ProjectManager);

         var login = await Read(await Login(user.Email, Password), HttpStatusCode.OK);
         var me = await Read(
            await WithToken(login.GetProperty("accessToken").GetString()!).GetAsync("/api/auth/me"),
            HttpStatusCode.OK);

         Assert.Equal(user.Id, me.GetProperty("id").GetGuid());
         Assert.Equal("Ana Popescu", me.GetProperty("name").GetString());
         Assert.Equal(user.Email, me.GetProperty("email").GetString());
         Assert.Equal("ProjectManager", me.GetProperty("role").GetString());
         Assert.Equal(me.ToString(), login.GetProperty("profile").ToString());
      }

      [Fact]
      public async Task Login_WithWrongEmailWrongPasswordOrInactiveUser_FailsIdentically()   // AC-6.1.2, AC-6.1.3
      {
         var user = await AddUser(UserRole.Employee);
         var inactive = await AddUser(UserRole.Employee, "Carol");
         await ChangeUser(inactive.Id, carol => carol.DeactivateUser());

         var details = new List<string?>();
         foreach (var response in new[]
         {
            await Login("nobody@example.com", Password),
            await Login(user.Email, "wrong-password"),
            await Login(inactive.Email, Password)
         })
         {
            details.Add((await ReadProblem(response, HttpStatusCode.Unauthorized)).GetProperty("detail").GetString());
         }

         Assert.Single(details.Distinct());
      }

      [Fact]
      public async Task Login_WithoutPassword_IsInvalid()
         => await AssertInvalid(await Login("ana@example.com", ""), "password");

      [Fact]
      public async Task Password_IsStoredOnlyAsAHash()   // AC-6.1.4
      {
         await AddUser(UserRole.Employee);

         await WithServices(async services =>
         {
            var hash = await services.GetRequiredService<TeamFlowDbContext>().Database
               .SqlQuery<string>($"SELECT PasswordHash AS Value FROM UserCredentials")
               .SingleAsync();
            Assert.DoesNotContain(Password, hash);
            Assert.True(hash.Length > 60);
         });
      }

      [Fact]
      public void OnlyLogin_AllowsAnonymousAccess()   // AC-API-1
      {
         var anonymous = Api.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Cast<RouteEndpoint>()
            .Select(endpoint => endpoint.RoutePattern.RawText);

         Assert.Equal(["api/auth/login"], anonymous);
      }

      [Theory]
      [InlineData("/api/auth/me")]
      [InlineData("/api/users")]
      [InlineData("/api/projects")]
      public async Task WithoutToken_IsUnauthorized(string url)   // AC-6.2.2
         => await ReadProblem(await Anonymous.GetAsync(url), HttpStatusCode.Unauthorized);

      [Fact]
      public async Task WithExpiredForgedOrMalformedToken_IsUnauthorized()   // AC-6.2.2
      {
         var user = await AddUser(UserRole.Employee);
         var settings = Api.Services.GetRequiredService<JwtSettings>();
         var forgedSettings = settings with { SigningKey = new(Guid.NewGuid().ToByteArray().Concat(Guid.NewGuid().ToByteArray()).ToArray()) };

         var expired = new JwtTokenIssuer(settings, new PastClock()).Issue(user.Id).Value;
         var forged = new JwtTokenIssuer(forgedSettings, TimeProvider.System).Issue(user.Id).Value;

         foreach (var token in new[] { expired, forged, "not-a-token" })
         {
            await ReadProblem(await WithToken(token).GetAsync("/api/auth/me"), HttpStatusCode.Unauthorized);
         }
      }

      [Fact]
      public async Task DeactivatingAUser_EndsTheirAccessAtOnce()   // US-1.3
      {
         var user = await AddUser(UserRole.Employee);
         var client = await SignIn(user);

         await ChangeUser(user.Id, ana => ana.DeactivateUser());

         await ReadProblem(await client.GetAsync("/api/auth/me"), HttpStatusCode.Unauthorized);
      }

      [Fact]
      public async Task ChangingAUsersRole_TakesEffectAtOnce()
      {
         var user = await AddUser(UserRole.Administrator);
         var client = await SignIn(user);

         await ChangeUser(user.Id, ana => ana.UpdateUser(ana.FirstName, ana.LastName, ana.Email, UserRole.Employee));

         await ReadProblem(await client.GetAsync("/api/users"), HttpStatusCode.Forbidden);
      }

      private sealed class PastClock : TimeProvider
      {
         public override DateTimeOffset GetUtcNow() => DateTimeOffset.UtcNow.AddDays(-1);
      }
   }
}
