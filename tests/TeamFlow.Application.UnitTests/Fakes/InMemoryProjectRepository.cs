using TeamFlow.Application.Abstractions;
using TeamFlow.Domain.Entities;

namespace TeamFlow.Application.UnitTests.Fakes
{
   public sealed class InMemoryProjectRepository : IProjectRepository
   {
      private readonly List<Project> _projects = new();

      public IReadOnlyList<Project> Projects => _projects;

      public int SaveCount { get; private set; }

      public Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
         => Task.FromResult(_projects.SingleOrDefault(project => project.Id == id));

      public Task<Project?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken = default)
         => GetByIdAsync(id, cancellationToken);

      public Task AddAsync(Project project, CancellationToken cancellationToken = default)
      {
         _projects.Add(project);
         return Task.CompletedTask;
      }

      public Task SaveChangesAsync(CancellationToken cancellationToken = default)
      {
         SaveCount++;
         return Task.CompletedTask;
      }
   }
}
