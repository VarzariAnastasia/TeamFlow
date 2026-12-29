using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Authorization;
using TeamFlow.Application.Common;
using TeamFlow.Application.Exceptions;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.Users
{
   public sealed class UserService
   {
      public const int DefaultPage = 1;
      public const int DefaultPageSize = 20;
      public const int MaxPageSize = 100;

      private readonly IUserRepository _users;
      private readonly TimeProvider _clock;

      public UserService(IUserRepository users, TimeProvider clock)
      {
         _users = users;
         _clock = clock;
      }

      public async Task<UserDto> CreateAsync(Actor actor, CreateUserCommand command, CancellationToken cancellationToken = default)
      {
         RequireAdministrator(actor);

         var input = UserValidator.Validate(command.FirstName, command.LastName, command.Email, command.Role);
         if (await _users.EmailExistsAsync(input.Email, excludingUserId: null, cancellationToken))
         {
            throw FieldValidationException.For("Email", "A user with this email already exists.");
         }

         var user = new User(input.FirstName, input.LastName, input.Email, input.Role, UtcNow());
         await _users.AddAsync(user, cancellationToken);
         await _users.SaveChangesAsync(cancellationToken);
         return ToDto(user);
      }

      public async Task<UserDto> GetAsync(Actor actor, Guid userId, CancellationToken cancellationToken = default)
      {
         RequireCanViewUsers(actor);
         var user = await GetRequiredAsync(userId, cancellationToken);
         return ToDto(user);
      }

      public async Task<UserDto> UpdateAsync(Actor actor, Guid userId, UpdateUserCommand command, CancellationToken cancellationToken = default)
      {
         RequireAdministrator(actor);

         var input = UserValidator.Validate(command.FirstName, command.LastName, command.Email, command.Role);
         var user = await GetRequiredAsync(userId, cancellationToken);

         if (await _users.EmailExistsAsync(input.Email, user.Id, cancellationToken))
         {
            throw FieldValidationException.For("Email", "A user with this email already exists.");
         }

         if (user.IsActive
            && user.Role == UserRole.Administrator
            && input.Role != UserRole.Administrator
            && await _users.CountActiveAdministratorsAsync(cancellationToken) <= 1)
         {
            throw new ConflictException("The last active administrator cannot change role.");
         }

         user.UpdateUser(input.FirstName, input.LastName, input.Email, input.Role);
         await _users.SaveChangesAsync(cancellationToken);
         return ToDto(user);
      }

      public async Task DeactivateAsync(Actor actor, Guid userId, CancellationToken cancellationToken = default)
      {
         RequireAdministrator(actor);

         var user = await GetRequiredAsync(userId, cancellationToken);
         if (user.Id == actor.UserId)
         {
            throw new ConflictException("An administrator cannot deactivate their own account.");
         }

         if (user.IsActive
            && user.Role == UserRole.Administrator
            && await _users.CountActiveAdministratorsAsync(cancellationToken) <= 1)
         {
            throw new ConflictException("The last active administrator cannot be deactivated.");
         }

         user.DeactivateUser();
         await _users.SaveChangesAsync(cancellationToken);
      }

      public async Task<PagedResult<UserDto>> SearchAsync(Actor actor, UserSearchQuery query, CancellationToken cancellationToken = default)
      {
         RequireCanViewUsers(actor);
         ValidatePaging(query.Page, query.PageSize);

         var search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();
         var page = await _users.SearchAsync(
            new UserSearchCriteria(search, query.IsActive, query.Page, query.PageSize),
            cancellationToken);

         return new PagedResult<UserDto>(
            page.Items.Select(ToDto).ToList(),
            page.TotalCount,
            query.Page,
            query.PageSize);
      }

      private async Task<User> GetRequiredAsync(Guid userId, CancellationToken cancellationToken)
      {
         var user = await _users.GetByIdAsync(userId, cancellationToken);
         if (user is null)
         {
            throw new NotFoundException($"User '{userId}' was not found.");
         }

         return user;
      }

      private DateTime UtcNow() => _clock.GetUtcNow().UtcDateTime;

      private static void ValidatePaging(int page, int pageSize)
      {
         var errors = new Dictionary<string, string[]>();
         if (page < DefaultPage)
         {
            errors["Page"] = ["Page must be at least 1."];
         }

         if (pageSize < 1 || pageSize > MaxPageSize)
         {
            errors["PageSize"] = ["Page size must be between 1 and 100."];
         }

         if (errors.Count > 0)
         {
            throw new FieldValidationException(errors);
         }
      }

      private static void RequireAdministrator(Actor actor)
      {
         if (actor.Role != UserRole.Administrator)
         {
            throw new ForbiddenException("Only an administrator can manage users.");
         }
      }

      private static void RequireCanViewUsers(Actor actor)
      {
         if (actor.Role is not (UserRole.Administrator or UserRole.ProjectManager))
         {
            throw new ForbiddenException("You are not allowed to view users.");
         }
      }

      private static UserDto ToDto(User user)
         => new(user.Id, user.FirstName, user.LastName, user.Email, user.Role, user.IsActive, user.CreatedAt);
   }
}
