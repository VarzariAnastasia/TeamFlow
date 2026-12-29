using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.Auth
{
   public sealed record LoginCommand(string? Email, string? Password);

   public sealed record ProfileDto(Guid Id, string Name, string Email, UserRole Role);

   public sealed record LoginResultDto(string AccessToken, DateTime ExpiresAt, ProfileDto Profile);
}
