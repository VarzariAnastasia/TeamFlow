using Microsoft.AspNetCore.Mvc;
using TeamFlow.Api.Auth;
using TeamFlow.Application.Common;
using TeamFlow.Application.Users;

namespace TeamFlow.Api.Controllers
{
   [ApiController]
   [Route("api/users")]
   public sealed class UsersController : ControllerBase
   {
      private readonly UserService _users;

      public UsersController(UserService users)
      {
         _users = users;
      }

      [HttpGet]
      public Task<PagedResult<UserDto>> Search([FromQuery] UserSearchQuery query, CancellationToken cancellationToken)
         => _users.SearchAsync(User.GetActor(), query, cancellationToken);

      [HttpGet("{id:guid}")]
      public Task<UserDto> Get(Guid id, CancellationToken cancellationToken)
         => _users.GetAsync(User.GetActor(), id, cancellationToken);

      [HttpPost]
      public async Task<ActionResult<UserDto>> Create(CreateUserCommand command, CancellationToken cancellationToken)
      {
         var user = await _users.CreateAsync(User.GetActor(), command, cancellationToken);
         return CreatedAtAction(nameof(Get), new { id = user.Id }, user);
      }

      [HttpPut("{id:guid}")]
      public async Task<IActionResult> Update(Guid id, UpdateUserCommand command, CancellationToken cancellationToken)
      {
         await _users.UpdateAsync(User.GetActor(), id, command, cancellationToken);
         return NoContent();
      }

      [HttpPatch("{id:guid}/deactivate")]
      public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
      {
         await _users.DeactivateAsync(User.GetActor(), id, cancellationToken);
         return NoContent();
      }
   }
}
