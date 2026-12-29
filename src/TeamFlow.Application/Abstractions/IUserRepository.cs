using TeamFlow.Domain.Entities;

namespace TeamFlow.Application.Abstractions
{
   public sealed record UserSearchCriteria(string? Search, bool? IsActive, int Page, int PageSize);

   public sealed record UserSearchPage(IReadOnlyList<User> Items, int TotalCount);

   /// <summary>
   /// Filter, sort, then page in the database (AC-PG-5). Do not load every user into memory.
   /// </summary>
   public interface IUserRepository
   {
      Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

      Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

      Task<bool> EmailExistsAsync(string email, Guid? excludingUserId, CancellationToken cancellationToken = default);

      Task<int> CountActiveAdministratorsAsync(CancellationToken cancellationToken = default);

      Task AddAsync(User user, CancellationToken cancellationToken = default);

      Task<UserSearchPage> SearchAsync(UserSearchCriteria criteria, CancellationToken cancellationToken = default);

      Task SaveChangesAsync(CancellationToken cancellationToken = default);
   }
}
