using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TeamFlow.Application.Abstractions;

namespace TeamFlow.Api.Auth
{
   public sealed class JwtTokenIssuer : IAccessTokenIssuer
   {
      private static readonly JsonWebTokenHandler Handler = new();

      private readonly JwtSettings _settings;
      private readonly TimeProvider _clock;

      public JwtTokenIssuer(JwtSettings settings, TimeProvider clock)
      {
         _settings = settings;
         _clock = clock;
      }

      /// <summary>
      /// The token holds only the user id. The role is read from the database on each request.
      /// </summary>
      public AccessToken Issue(Guid userId)
      {
         var now = _clock.GetUtcNow().UtcDateTime;
         var expiresAt = now.Add(_settings.Lifetime);

         var token = Handler.CreateToken(new SecurityTokenDescriptor
         {
            Issuer = _settings.Issuer,
            Audience = _settings.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            Claims = new Dictionary<string, object> { [JwtRegisteredClaimNames.Sub] = userId.ToString() },
            SigningCredentials = new SigningCredentials(_settings.SigningKey, SecurityAlgorithms.HmacSha256)
         });

         return new AccessToken(token, expiresAt);
      }
   }
}
