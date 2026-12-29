using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Auth;
using TeamFlow.Application.Authorization;
using TeamFlow.Application.Exceptions;
using TeamFlow.Application.UnitTests.Fakes;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.UnitTests.Auth
{
   public class AuthServiceTests
   {
      private const string Password = "initial-password";
      private static readonly DateTime Now = new(2026, 11, 23, 10, 0, 0, DateTimeKind.Utc);

      private readonly InMemoryUserRepository _users = new();
      private readonly InMemoryUserCredentials _credentials = new();
      private readonly AuthService _service;

      public AuthServiceTests()
      {
         _service = new AuthService(_users, _credentials, new FakeTokenIssuer());
      }

      [Fact]
      public async Task Login_WithValidCredentials_ReturnsTokenAndProfile()   // AC-6.1.1
      {
         var user = await AddUser();

         var result = await _service.LoginAsync(new LoginCommand(" ANA@example.com ", Password));

         Assert.Equal($"token-{user.Id}", result.AccessToken);
         Assert.Equal(new ProfileDto(user.Id, "Ana Popescu", "ana@example.com", UserRole.Employee), result.Profile);
      }

      [Fact]
      public async Task Login_WithWrongEmailWrongPasswordOrInactiveUser_FailsIdentically()   // AC-6.1.2, AC-6.1.3, BR-U3
      {
         await AddUser();
         (await AddUser("carol@example.com")).DeactivateUser();

         var wrongEmail = await FailLogin("nobody@example.com", Password);
         var wrongPassword = await FailLogin("ana@example.com", "wrong-password");
         var inactive = await FailLogin("carol@example.com", Password);

         Assert.Equal(wrongEmail.Message, wrongPassword.Message);
         Assert.Equal(wrongEmail.Message, inactive.Message);
      }

      [Fact]
      public async Task Login_WithoutEmailAndPassword_ReturnsAnErrorPerField()
      {
         var exception = await Assert.ThrowsAsync<FieldValidationException>(() =>
            _service.LoginAsync(new LoginCommand(" ", null)));

         Assert.Equal(["Email", "Password"], exception.Errors.Keys.Order());
      }

      [Fact]
      public async Task GetProfile_ReturnsTheActorsProfile()   // AC-6.2.1
      {
         var user = await AddUser();

         var profile = await _service.GetProfileAsync(new Actor(user.Id, user.Role));

         Assert.Equal(new ProfileDto(user.Id, "Ana Popescu", "ana@example.com", UserRole.Employee), profile);
      }

      private Task<InvalidCredentialsException> FailLogin(string email, string password)
         => Assert.ThrowsAsync<InvalidCredentialsException>(() => _service.LoginAsync(new LoginCommand(email, password)));

      private async Task<User> AddUser(string email = "ana@example.com")
      {
         var user = new User("Ana", "Popescu", email, UserRole.Employee, Now);
         await _users.AddAsync(user);
         _credentials.Add(user.Id, Password);
         return user;
      }

      private sealed class FakeTokenIssuer : IAccessTokenIssuer
      {
         public AccessToken Issue(Guid userId) => new($"token-{userId}", Now.AddHours(1));
      }
   }
}
