using Microsoft.EntityFrameworkCore;
using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Exceptions;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;
using TeamFlow.Infrastructure.Persistence.Configurations;

namespace TeamFlow.Infrastructure.Persistence.Repositories
{
   internal sealed class UserRepository : IUserRepository
   {
      private readonly TeamFlowDbContext _db;

      public UserRepository(TeamFlowDbContext db)
      {
         _db = db;
      }

      public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
         => _db.Users.SingleOrDefaultAsync(user => user.Id == id, cancellationToken);

      public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
      {
         var normalized = email.Trim().ToLowerInvariant();
         return _db.Users.SingleOrDefaultAsync(user => user.Email == normalized, cancellationToken);
      }

      public Task<bool> EmailExistsAsync(string email, Guid? excludingUserId, CancellationToken cancellationToken = default)
      {
         var normalized = email.Trim().ToLowerInvariant();
         return _db.Users.AnyAsync(
            user => user.Email == normalized && (excludingUserId == null || user.Id != excludingUserId),
            cancellationToken);
      }

      public Task<int> CountActiveAdministratorsAsync(CancellationToken cancellationToken = default)
         => _db.Users.CountAsync(user => user.IsActive && user.Role == UserRole.Administrator, cancellationToken);

      public Task AddAsync(User user, CancellationToken cancellationToken = default)
      {
         _db.Users.Add(user);
         return Task.CompletedTask;
      }

      public async Task<UserSearchPage> SearchAsync(UserSearchCriteria criteria, CancellationToken cancellationToken = default)
      {
         var query = _db.Users.AsNoTracking();

         if (criteria.IsActive is bool isActive)
         {
            query = query.Where(user => user.IsActive == isActive);
         }

         if (criteria.Search is string search)
         {
            query = query.Where(user =>
               user.FirstName.Contains(search)
               || user.LastName.Contains(search)
               || user.Email.Contains(search));
         }

         var totalCount = await query.CountAsync(cancellationToken);
         var items = await query
            .OrderBy(user => user.LastName)
            .ThenBy(user => user.FirstName)
            .ThenBy(user => user.Id)
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToListAsync(cancellationToken);

         return new UserSearchPage(items, totalCount);
      }

      public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
      {
         try
         {
            await _db.SaveChangesAsync(cancellationToken);
         }
         catch (DbUpdateException exception) when (exception.IsUniqueViolationOf(UserConfiguration.EmailIndexName))
         {
            // Another request took the email after EmailExistsAsync ran. Fail the same way as that check (AC-1.1.2).
            throw FieldValidationException.For("Email", "A user with this email already exists.");
         }
      }
   }
}
