namespace TeamFlow.Application.Abstractions
{
   public sealed record AccessToken(string Value, DateTime ExpiresAt);

   public interface IAccessTokenIssuer
   {
      AccessToken Issue(Guid userId);
   }
}
