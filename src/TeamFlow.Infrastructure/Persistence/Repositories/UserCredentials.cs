using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TeamFlow.Application.Abstractions;

namespace TeamFlow.Infrastructure.Persistence.Repositories
{
   /// <summary>
   /// Hashes with the ASP.NET Core Identity password hasher (AC-6.1.4).
   /// </summary>
   internal sealed class UserCredentials : IUserCredentials
   {
      private static readonly object HasherUser = new();
      private static readonly PasswordHasher<object> Hasher = new();
      private static readonly string UnknownUserHash = Hash(Guid.NewGuid().ToString());

      private readonly TeamFlowDbContext _db;

      public UserCredentials(TeamFlowDbContext db)
      {
         _db = db;
      }

      public void Add(Guid userId, string password)
         => _db.UserCredentials.Add(new UserCredential { UserId = userId, PasswordHash = Hash(password) });

      public async Task<bool> VerifyAsync(Guid? userId, string password, CancellationToken cancellationToken = default)
      {
         var hash = await _db.UserCredentials
            .Where(credential => credential.UserId == userId)
            .Select(credential => credential.PasswordHash)
            .SingleOrDefaultAsync(cancellationToken);

         var result = Hasher.VerifyHashedPassword(HasherUser, hash ?? UnknownUserHash, password);
         return hash is not null && result != PasswordVerificationResult.Failed;
      }

      private static string Hash(string password) => Hasher.HashPassword(HasherUser, password);
   }
}
