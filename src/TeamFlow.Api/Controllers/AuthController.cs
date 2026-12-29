using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeamFlow.Api.Auth;
using TeamFlow.Application.Auth;

namespace TeamFlow.Api.Controllers
{
   [ApiController]
   [Route("api/auth")]
   public sealed class AuthController : ControllerBase
   {
      private readonly AuthService _auth;

      public AuthController(AuthService auth)
      {
         _auth = auth;
      }

      [AllowAnonymous]
      [HttpPost("login")]
      public Task<LoginResultDto> Login(LoginCommand command, CancellationToken cancellationToken)
         => _auth.LoginAsync(command, cancellationToken);

      [HttpGet("me")]
      public Task<ProfileDto> Me(CancellationToken cancellationToken)
         => _auth.GetProfileAsync(User.GetActor(), cancellationToken);
   }
}
