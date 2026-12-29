using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace TeamFlow.Api.Auth
{
   public sealed record JwtSettings(string Issuer, string Audience, TimeSpan Lifetime, SymmetricSecurityKey SigningKey)
   {
      private const int MinimumKeyBytes = 32;

      /// <summary>
      /// Fails at startup when a value is missing, instead of on the first sign-in. The key is a secret (AC-API-7).
      /// </summary>
      public static JwtSettings From(IConfiguration configuration)
      {
         var key = Encoding.UTF8.GetBytes(configuration["Jwt:SigningKey"] ?? string.Empty);
         if (key.Length < MinimumKeyBytes)
         {
            throw new InvalidOperationException(
               $"Jwt:SigningKey must be at least {MinimumKeyBytes} bytes long. In development, set it with 'dotnet user-secrets'.");
         }

         var lifetimeMinutes = configuration.GetValue<int>("Jwt:LifetimeMinutes");
         if (lifetimeMinutes <= 0)
         {
            throw new InvalidOperationException("Jwt:LifetimeMinutes must be greater than 0.");
         }

         return new JwtSettings(
            Required(configuration, "Jwt:Issuer"),
            Required(configuration, "Jwt:Audience"),
            TimeSpan.FromMinutes(lifetimeMinutes),
            new SymmetricSecurityKey(key));
      }

      private static string Required(IConfiguration configuration, string key)
         => configuration[key] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"{key} is not configured.");
   }
}
