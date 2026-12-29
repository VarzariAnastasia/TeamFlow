using Microsoft.EntityFrameworkCore;
using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Exceptions;
using TeamFlow.Domain.Entities;
using TeamFlow.Infrastructure.Persistence.Configurations;

namespace TeamFlow.Infrastructure.Persistence.Repositories
{
   internal sealed class ProjectRepository : IProjectRepository
   {
      private readonly TeamFlowDbContext _db;

      public ProjectRepository(TeamFlowDbContext db)
      {
         _db = db;
      }

      public Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
         => _db.Projects
            .Include(project => project.Members)
            .SingleOrDefaultAsync(project => project.Id == id, cancellationToken);

      public Task AddAsync(Project project, CancellationToken cancellationToken = default)
      {
         _db.Projects.Add(project);
         return Task.CompletedTask;
      }

      public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
      {
         try
         {
            await _db.SaveChangesAsync(cancellationToken);
         }
         catch (DbUpdateException exception) when (exception.IsUniqueViolationOf(ProjectMemberConfiguration.PrimaryKeyName))
         {
            // BR-P11. Another request added the same member first.
            throw new ConflictException("The user is already a member of this project.");
         }
         catch (DbUpdateConcurrencyException)
         {
            // Another request removed the same member first.
            throw new ConflictException("The project was changed by someone else. Reload it and try again.");
         }
      }
   }
}
