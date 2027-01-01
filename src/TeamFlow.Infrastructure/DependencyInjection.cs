using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TeamFlow.Application.Abstractions;
using TeamFlow.Infrastructure.Persistence;
using TeamFlow.Infrastructure.Persistence.Repositories;

namespace TeamFlow.Infrastructure
{
   public static class DependencyInjection
   {
      public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
      {
         services.AddDbContext<TeamFlowDbContext>(options => options.UseTeamFlowSqlServer(connectionString));

         services.AddScoped<IUserRepository, UserRepository>();
         services.AddScoped<IProjectRepository, ProjectRepository>();
         services.AddScoped<ITaskRepository, TaskRepository>();
         services.AddScoped<ICommentRepository, CommentRepository>();
         services.AddScoped<IProjectReader, ProjectReader>();
         services.AddScoped<ITaskReader, TaskReader>();
         services.AddScoped<IDashboardReader, DashboardReader>();
         services.AddScoped<IUserCredentials, UserCredentials>();
         services.AddScoped<DevelopmentSeeder>();
         return services;
      }

      /// <summary>
      /// Development only: applies pending migrations and adds the seed data to an empty database.
      /// </summary>
      public static async Task PrepareDevelopmentDatabaseAsync(this IServiceProvider services, string seedPassword)
      {
         await using var scope = services.CreateAsyncScope();
         await scope.ServiceProvider.GetRequiredService<TeamFlowDbContext>().Database.MigrateAsync();
         await scope.ServiceProvider.GetRequiredService<DevelopmentSeeder>().SeedAsync(seedPassword);
      }
   }
}
