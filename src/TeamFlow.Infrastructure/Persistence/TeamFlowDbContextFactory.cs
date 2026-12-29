using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TeamFlow.Infrastructure.Persistence
{
   /// <summary>
   /// Used only by the "dotnet ef" commands, to create and apply migrations on the local development database.
   /// </summary>
   internal sealed class TeamFlowDbContextFactory : IDesignTimeDbContextFactory<TeamFlowDbContext>
   {
      private const string LocalConnectionString =
         @"Server=(localdb)\MSSQLLocalDB;Database=TeamFlow;Trusted_Connection=True";

      public TeamFlowDbContext CreateDbContext(string[] args)
      {
         var options = new DbContextOptionsBuilder<TeamFlowDbContext>();
         options.UseTeamFlowSqlServer(LocalConnectionString);
         return new TeamFlowDbContext(options.Options);
      }
   }
}
