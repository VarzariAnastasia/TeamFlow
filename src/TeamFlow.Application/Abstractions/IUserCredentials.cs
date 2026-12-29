namespace TeamFlow.Application.Abstractions
{
   /// <summary>
   /// Stores passwords, only as hashes (AC-6.1.4). Kept apart from User so a hash can never end up in a response.
   /// </summary>
   public interface IUserCredentials
   {
      /// <summary>
      /// Adds the password of a new user. It is saved together with the user by IUserRepository.SaveChangesAsync.
      /// </summary>
      void Add(Guid userId, string password);

      /// <summary>
      /// Pass null when no user was found. This takes as long as a real check, so timing does not reveal
      /// which emails exist (AC-6.1.2).
      /// </summary>
      Task<bool> VerifyAsync(Guid? userId, string password, CancellationToken cancellationToken = default);
   }
}
