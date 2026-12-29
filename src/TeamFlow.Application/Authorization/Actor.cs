using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.Authorization
{
   public sealed record Actor(Guid UserId, UserRole Role);
}
