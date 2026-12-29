using TeamFlow.Domain.Entities;

namespace TeamFlow.Application.Abstractions
{
   public interface IProjectRepository
   {
      /// <summary>
      /// Loads the project together with its members. Access checks and membership rules depend on them.
      /// </summary>
      Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

      Task AddAsync(Project project, CancellationToken cancellationToken = default);

      /// <summary>
      /// Saves the project and its members in one transaction (AC-2.1.5).
      /// </summary>
      Task SaveChangesAsync(CancellationToken cancellationToken = default);
   }
}
