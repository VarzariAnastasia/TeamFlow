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
         services.AddScoped<IProjectReader, ProjectReader>();
         return services;
      }
   }
}
