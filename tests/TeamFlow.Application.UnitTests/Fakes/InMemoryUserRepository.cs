using TeamFlow.Application.Abstractions;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.UnitTests.Fakes
{
   public sealed class InMemoryUserRepository : IUserRepository
   {
      private readonly List<User> _users = new();
      private readonly Dictionary<Guid, List<Guid>> _assignedTaskIds = new();

      public void AssignTask(Guid userId, Guid taskId)
      {
         if (!_assignedTaskIds.TryGetValue(userId, out var taskIds))
         {
            taskIds = new List<Guid>();
            _assignedTaskIds[userId] = taskIds;
         }

         taskIds.Add(taskId);
      }

      public IReadOnlyList<Guid> AssignedTasks(Guid userId)
         => _assignedTaskIds.TryGetValue(userId, out var taskIds) ? taskIds : [];

      public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
         => Task.FromResult(_users.SingleOrDefault(user => user.Id == id));

      public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
         => Task.FromResult(_users.SingleOrDefault(user =>
            user.Email.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase)));

      public Task<bool> EmailExistsAsync(string email, Guid? excludingUserId, CancellationToken cancellationToken = default)
      {
         var normalized = email.Trim().ToLowerInvariant();
         var exists = _users.Any(user =>
            user.Id != excludingUserId
            && user.Email.Equals(normalized, StringComparison.OrdinalIgnoreCase));
         return Task.FromResult(exists);
      }

      public Task<int> CountActiveAdministratorsAsync(CancellationToken cancellationToken = default)
         => Task.FromResult(_users.Count(user => user.IsActive && user.Role == UserRole.Administrator));

      public Task AddAsync(User user, CancellationToken cancellationToken = default)
      {
         _users.Add(user);
         return Task.CompletedTask;
      }

      public Task<UserSearchPage> SearchAsync(UserSearchCriteria criteria, CancellationToken cancellationToken = default)
      {
         IEnumerable<User> query = _users;

         if (criteria.IsActive is bool isActive)
         {
            query = query.Where(user => user.IsActive == isActive);
         }

         if (!string.IsNullOrWhiteSpace(criteria.Search))
         {
            var term = criteria.Search.Trim();
            query = query.Where(user =>
               user.FirstName.Contains(term, StringComparison.OrdinalIgnoreCase)
               || user.LastName.Contains(term, StringComparison.OrdinalIgnoreCase)
               || user.Email.Contains(term, StringComparison.OrdinalIgnoreCase));
         }

         var ordered = query
            .OrderBy(user => user.LastName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(user => user.FirstName, StringComparer.OrdinalIgnoreCase)
            .ToList();

         var items = ordered
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToList();

         return Task.FromResult(new UserSearchPage(items, ordered.Count));
      }

      public Task SaveChangesAsync(CancellationToken cancellationToken = default)
         => Task.CompletedTask;
   }
}
