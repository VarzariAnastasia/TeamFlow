using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Authorization;
using TeamFlow.Application.Exceptions;
using TeamFlow.Domain.Entities;

namespace TeamFlow.Application.Auth
{
   public sealed class AuthService
   {
      private readonly IUserRepository _users;
      private readonly IUserCredentials _credentials;
      private readonly IAccessTokenIssuer _tokens;

      public AuthService(IUserRepository users, IUserCredentials credentials, IAccessTokenIssuer tokens)
      {
         _users = users;
         _credentials = credentials;
         _tokens = tokens;
      }

      public async Task<LoginResultDto> LoginAsync(LoginCommand command, CancellationToken cancellationToken = default)
      {
         var errors = new Dictionary<string, string[]>();
         if (string.IsNullOrWhiteSpace(command.Email))
         {
            errors["Email"] = ["Email is required."];
         }

         if (string.IsNullOrEmpty(command.Password))
         {
            errors["Password"] = ["Password is required."];
         }

         if (errors.Count > 0)
         {
            throw new FieldValidationException(errors);
         }

         var user = await _users.GetByEmailAsync(command.Email!, cancellationToken);
         var passwordMatches = await _credentials.VerifyAsync(user?.Id, command.Password!, cancellationToken);
         if (user is null || !passwordMatches || !user.IsActive)
         {
            throw new InvalidCredentialsException();
         }

         var token = _tokens.Issue(user.Id);
         return new LoginResultDto(token.Value, token.ExpiresAt, ToProfile(user));
      }

      public async Task<ProfileDto> GetProfileAsync(Actor actor, CancellationToken cancellationToken = default)
      {
         var user = await _users.GetByIdAsync(actor.UserId, cancellationToken)
            ?? throw new NotFoundException($"User '{actor.UserId}' was not found.");
         return ToProfile(user);
      }

      private static ProfileDto ToProfile(User user) => new(user.Id, user.FullName, user.Email, user.Role);
   }
}
