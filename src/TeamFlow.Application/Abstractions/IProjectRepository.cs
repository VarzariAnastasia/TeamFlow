using TeamFlow.Domain.Entities;

namespace TeamFlow.Application.Abstractions
{
   public interface IProjectRepository
   {
      /// <summary>
      /// Loads the project together with its members. Access checks and membership rules depend on them.
      /// </summary>
      Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

      /// <summary>
      /// Like GetByIdAsync, but other changes to this project, its members or its tasks wait until SaveChangesAsync
      /// or the end of the request. Without it, a task could be assigned to someone who is just being removed.
      /// </summary>
      Task<Project?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken = default);

      Task AddAsync(Project project, CancellationToken cancellationToken = default);

      /// <summary>
      /// Saves the project and its members in one transaction (AC-2.1.5).
      /// </summary>
      Task SaveChangesAsync(CancellationToken cancellationToken = default);
   }
}
