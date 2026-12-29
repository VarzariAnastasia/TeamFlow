using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Exceptions;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Infrastructure.IntegrationTests
{
   public class UserRepositoryTests : DatabaseTest
   {
      public UserRepositoryTests(DatabaseFixture database) : base(database)
      {
      }

      [Fact]
      public async Task SavedUser_IsReloadedWithAllFields()
      {
         var user = NewUser("Ana", role: UserRole.ProjectManager);
         var repository = NewScope<IUserRepository>();
         await repository.AddAsync(user);
         await repository.SaveChangesAsync();

         var loaded = await NewScope<IUserRepository>().GetByIdAsync(user.Id);

         Assert.NotNull(loaded);
         Assert.NotSame(user, loaded);
         Assert.Equal("Ana Popescu", loaded.FullName);
         Assert.Equal("ana.popescu@example.com", loaded.Email);
         Assert.Equal(UserRole.ProjectManager, loaded.Role);
         Assert.True(loaded.IsActive);
         Assert.Equal(Now, loaded.CreatedAt);
         Assert.Equal(DateTimeKind.Utc, loaded.CreatedAt.Kind);   // BR-X1
      }

      [Fact]
      public async Task Save_WhenEmailWasTakenMeanwhile_FailsOnEmail()   // BR-U2, AC-1.1.2
      {
         var first = NewScope<IUserRepository>();
         var second = NewScope<IUserRepository>();
         await first.AddAsync(NewUser("Ana"));
         await second.AddAsync(NewUser("Ana"));
         await first.SaveChangesAsync();

         var exception = await Assert.ThrowsAsync<FieldValidationException>(() => second.SaveChangesAsync());

         Assert.Equal("Email", Assert.Single(exception.Errors).Key);
      }

      [Fact]
      public async Task EmailExists_IgnoresCaseAndTheExcludedUser()   // BR-U2
      {
         var user = NewUser("Ana");
         await Save(user);
         var repository = NewScope<IUserRepository>();

         Assert.True(await repository.EmailExistsAsync(" ANA.Popescu@example.com ", excludingUserId: null));
         Assert.False(await repository.EmailExistsAsync(user.Email, excludingUserId: user.Id));
         Assert.False(await repository.EmailExistsAsync("bob@example.com", excludingUserId: null));
      }

      [Fact]
      public async Task CountActiveAdministrators_LeavesOutInactiveAndOtherRoles()   // BR-U5
      {
         var inactive = NewUser("Ina", role: UserRole.Administrator);
         inactive.DeactivateUser();
         await Save(NewUser("Ada", role: UserRole.Administrator), inactive, NewUser("Bob"));

         Assert.Equal(1, await NewScope<IUserRepository>().CountActiveAdministratorsAsync());
      }

      [Theory]
      [InlineData("ANA", "Ana")]
      [InlineData("ionesc", "Bob")]
      [InlineData("bob.ionescu@", "Bob")]
      public async Task Search_MatchesNameOrEmailIgnoringCase(string search, string expected)   // AC-1.4.1
      {
         await Save(NewUser("Ana", "Popescu"), NewUser("Bob", "Ionescu"));

         var page = await NewScope<IUserRepository>().SearchAsync(new UserSearchCriteria(search, null, 1, 20));

         Assert.Equal(expected, Assert.Single(page.Items).FirstName);
      }

      [Fact]
      public async Task Search_TreatsWildcardsAsText()
      {
         await Save(NewUser("Ana"));

         var page = await NewScope<IUserRepository>().SearchAsync(new UserSearchCriteria("%", null, 1, 20));

         Assert.Empty(page.Items);
      }

      [Fact]
      public async Task Search_FiltersActiveThenSortsThenPages()   // AC-1.4.2, AC-1.4.3, AC-PG-5
      {
         var inactive = NewUser("Aaron", "Aaa");
         inactive.DeactivateUser();
         await Save(NewUser("Dan", "Zamfir"), NewUser("Bob", "Popescu"), NewUser("Ana", "Popescu"), NewUser("Eva", "Ionescu"), inactive);
         var repository = NewScope<IUserRepository>();

         var first = await repository.SearchAsync(new UserSearchCriteria(null, true, 1, 3));
         var second = await repository.SearchAsync(new UserSearchCriteria(null, true, 2, 3));

         Assert.Equal(["Eva", "Ana", "Bob"], first.Items.Select(user => user.FirstName));
         Assert.Equal(["Dan"], second.Items.Select(user => user.FirstName));
         Assert.Equal(4, first.TotalCount);
      }
   }
}
