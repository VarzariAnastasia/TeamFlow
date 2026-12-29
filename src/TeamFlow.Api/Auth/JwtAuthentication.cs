using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Authorization;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Api.Auth
{
   public static class JwtAuthentication
   {
      private const string RoleClaim = "role";

      public static void AddJwtAuthentication(this IServiceCollection services, JwtSettings settings)
      {
         services.AddSingleton(settings);
         services.AddSingleton<IAccessTokenIssuer, JwtTokenIssuer>();
         services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
         {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
               ValidIssuer = settings.Issuer,
               ValidAudience = settings.Audience,
               IssuerSigningKey = settings.SigningKey,
               ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
               ClockSkew = TimeSpan.FromSeconds(30)
            };
            options.Events = new JwtBearerEvents { OnTokenValidated = LoadCurrentUserAsync };
         });
      }

      public static Actor GetActor(this ClaimsPrincipal principal)
         => new(
            Guid.Parse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub)!),
            Enum.Parse<UserRole>(principal.FindFirstValue(RoleClaim)!));

      /// <summary>
      /// Checks the user on every request, so deactivating someone or changing their role takes effect at once
      /// instead of when their token expires.
      /// </summary>
      private static async Task LoadCurrentUserAsync(TokenValidatedContext context)
      {
         var users = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
         var user = Guid.TryParse(context.Principal!.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId)
            ? await users.GetByIdAsync(userId, context.HttpContext.RequestAborted)
            : null;

         if (user is not { IsActive: true })
         {
            context.Fail("The user does not exist or is inactive.");
            return;
         }

         ((ClaimsIdentity)context.Principal!.Identity!).AddClaim(new Claim(RoleClaim, user.Role.ToString()));
      }
   }
}
