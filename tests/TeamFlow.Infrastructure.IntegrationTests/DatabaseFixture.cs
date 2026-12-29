using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TeamFlow.Infrastructure.Persistence;

namespace TeamFlow.Infrastructure.IntegrationTests
{
   /// <summary>
   /// Creates a LocalDB database used only by these tests, through the real migrations, and drops it at the end.
   /// It is separate from the TeamFlow development database.
   /// </summary>
   public sealed class DatabaseFixture : IAsyncLifetime
   {
      private const string ConnectionString =
         @"Server=(localdb)\MSSQLLocalDB;Database=TeamFlow_IntegrationTests;Trusted_Connection=True";

      private readonly ServiceProvider _provider = new ServiceCollection()
         .AddSingleton(TimeProvider.System)
         .AddInfrastructure(ConnectionString)
         .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

      /// <summary>
      /// Each scope has its own DbContext, like one API request.
      /// </summary>
      public IServiceScope CreateScope() => _provider.CreateScope();

      public async Task InitializeAsync()
      {
         using var scope = CreateScope();
         var database = scope.ServiceProvider.GetRequiredService<TeamFlowDbContext>().Database;
         await database.EnsureDeletedAsync();
         await database.MigrateAsync();
      }

      public async Task DisposeAsync()
      {
         using (var scope = CreateScope())
         {
            await scope.ServiceProvider.GetRequiredService<TeamFlowDbContext>().Database.EnsureDeletedAsync();
         }

         await _provider.DisposeAsync();
      }
   }

   [CollectionDefinition(Name)]
   public sealed class DatabaseCollection : ICollectionFixture<DatabaseFixture>
   {
      public const string Name = "Database";
   }
}
