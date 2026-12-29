using TeamFlow.Application.Abstractions;

namespace TeamFlow.Application.UnitTests.Fakes
{
   public sealed class InMemoryUserCredentials : IUserCredentials
   {
      private readonly Dictionary<Guid, string> _passwords = new();

      public void Add(Guid userId, string password) => _passwords.Add(userId, password);

      public Task<bool> VerifyAsync(Guid? userId, string password, CancellationToken cancellationToken = default)
         => Task.FromResult(userId is Guid id && _passwords.TryGetValue(id, out var stored) && stored == password);
   }
}
