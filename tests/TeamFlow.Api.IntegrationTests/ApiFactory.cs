using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TeamFlow.Infrastructure.Persistence;

namespace TeamFlow.Api.IntegrationTests
{
   /// <summary>
   /// Runs the real API in memory against its own LocalDB database, which is dropped at the end.
   /// </summary>
   public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
   {
      public const string FrontendOrigin = "http://frontend.test";

      private readonly string _signingKey = $"{Guid.NewGuid()}{Guid.NewGuid()}";

      protected override void ConfigureWebHost(IWebHostBuilder builder)
      {
         builder.UseEnvironment("Testing");
         builder.UseSetting(
            "ConnectionStrings:TeamFlow",
            @"Server=(localdb)\MSSQLLocalDB;Database=TeamFlow_ApiTests;Trusted_Connection=True");
         builder.UseSetting("Jwt:SigningKey", _signingKey);
         builder.UseSetting("Cors:FrontendOrigin", FrontendOrigin);
      }

      public async Task InitializeAsync()
      {
         await using var scope = Services.CreateAsyncScope();
         var database = scope.ServiceProvider.GetRequiredService<TeamFlowDbContext>().Database;
         await database.EnsureDeletedAsync();
         await database.MigrateAsync();
      }

      async Task IAsyncLifetime.DisposeAsync()
      {
         await using (var scope = Services.CreateAsyncScope())
         {
            await scope.ServiceProvider.GetRequiredService<TeamFlowDbContext>().Database.EnsureDeletedAsync();
         }

         await DisposeAsync();
      }
   }

   [CollectionDefinition(Name)]
   public sealed class ApiCollection : ICollectionFixture<ApiFactory>
   {
      public const string Name = "Api";
   }
}
