namespace TeamFlow.Infrastructure.Persistence
{
   internal sealed class UserCredential
   {
      public required Guid UserId { get; init; }
      public required string PasswordHash { get; init; }
   }
}
