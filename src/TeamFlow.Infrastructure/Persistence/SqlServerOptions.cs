using Microsoft.EntityFrameworkCore;

namespace TeamFlow.Infrastructure.Persistence
{
   internal static class SqlServerOptions
   {
      /// <summary>
      /// SQL Server 2016, the version of the local development database. EF Core targets a newer version by default.
      /// </summary>
      private const int CompatibilityLevel = 130;

      public static void UseTeamFlowSqlServer(this DbContextOptionsBuilder options, string connectionString)
         => options.UseSqlServer(connectionString, sql => sql.UseCompatibilityLevel(CompatibilityLevel));
   }
}
