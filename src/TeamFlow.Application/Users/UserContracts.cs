using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.Users
{
   public sealed record CreateUserCommand(string? FirstName, string? LastName, string? Email, UserRole? Role, string? Password);

   public sealed record UpdateUserCommand(string? FirstName, string? LastName, string? Email, UserRole? Role);

   public sealed record UserSearchQuery(string? Search, bool? IsActive, int Page = 1, int PageSize = 20);

   public sealed record UserDto(
      Guid Id,
      string FirstName,
      string LastName,
      string Email,
      UserRole Role,
      bool IsActive,
      DateTime CreatedAt);
}
