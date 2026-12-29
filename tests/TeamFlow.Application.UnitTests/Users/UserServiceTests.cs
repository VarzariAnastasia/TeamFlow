using TeamFlow.Application.Authorization;
using TeamFlow.Application.Exceptions;
using TeamFlow.Application.UnitTests.Fakes;
using TeamFlow.Application.Users;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.UnitTests.Users
{
   public class UserServiceTests
   {
      private static readonly DateTime Now = new(2026, 11, 23, 10, 0, 0, DateTimeKind.Utc);

      private const string Password = "initial-password";

      private readonly InMemoryUserRepository _repository = new();
      private readonly InMemoryUserCredentials _credentials = new();
      private readonly UserService _service;

      public UserServiceTests()
      {
         _service = new UserService(_repository, _credentials, new FixedClock(Now));
      }

      [Fact]
      public async Task Create_WithValidData_SavesActiveUserWithRoleAndCreatedAt()   // AC-1.1.1, BR-U1
      {
         var created = await _service.CreateAsync(
            Admin(),
            new CreateUserCommand("  Ana  ", " Popescu ", "  Ana@Example.COM ", UserRole.Employee, Password));

         Assert.Equal("Ana", created.FirstName);
         Assert.Equal("Popescu", created.LastName);
         Assert.Equal("ana@example.com", created.Email);
         Assert.Equal(UserRole.Employee, created.Role);
         Assert.True(created.IsActive);
         Assert.Equal(Now, created.CreatedAt);

         var stored = await _repository.GetByIdAsync(created.Id);
         Assert.NotNull(stored);
         Assert.Equal(created.Email, stored.Email);
      }

      [Fact]
      public async Task Create_WithExistingEmailInDifferentCase_FailsOnEmail()   // AC-1.1.2, BR-U2
      {
         await AddUser(email: "ana@example.com");

         var exception = await Assert.ThrowsAsync<FieldValidationException>(() =>
            _service.CreateAsync(Admin(), new CreateUserCommand("Ana", "Popescu", " ANA@Example.com ", UserRole.Employee, Password)));

         Assert.Equal("A user with this email already exists.", exception.Errors["Email"].Single());
      }

      [Fact]
      public async Task Create_StoresTheInitialPassword()   // US-1.1: "so that employees can sign in"
      {
         var created = await _service.CreateAsync(
            Admin(),
            new CreateUserCommand("Ana", "Popescu", "ana@example.com", UserRole.Employee, Password));

         Assert.True(await _credentials.VerifyAsync(created.Id, Password));
      }

      [Theory]
      [InlineData(null)]
      [InlineData("        ")]
      [InlineData("1234567")]
      public async Task Create_WithMissingOrShortPassword_FailsOnPassword(string? password)
      {
         var exception = await Assert.ThrowsAsync<FieldValidationException>(() =>
            _service.CreateAsync(Admin(), new CreateUserCommand("Ana", "Popescu", "ana@example.com", UserRole.Employee, password)));

         Assert.Equal("Password", Assert.Single(exception.Errors).Key);
      }

      [Fact]
      public async Task CreateAndUpdate_WithoutRole_FailOnRole()   // must never fall back to the first role, Administrator
      {
         var user = await AddUser();

         var create = await Assert.ThrowsAsync<FieldValidationException>(() =>
            _service.CreateAsync(Admin(), new CreateUserCommand("Bob", "Ionescu", "bob@example.com", null, Password)));
         var update = await Assert.ThrowsAsync<FieldValidationException>(() =>
            _service.UpdateAsync(Admin(), user.Id, new UpdateUserCommand("Ana", "Popescu", "ana@example.com", null)));

         Assert.Equal("Role", Assert.Single(create.Errors).Key);
         Assert.Equal("Role", Assert.Single(update.Errors).Key);
      }

      [Fact]
      public async Task Create_WithEmailOfAnInactiveUser_FailsOnEmail()   // BR-U2
      {
         var existing = await AddUser(email: "carol@teamflow.local");
         existing.DeactivateUser();

         var exception = await Assert.ThrowsAsync<FieldValidationException>(() =>
            _service.CreateAsync(Admin(), new CreateUserCommand("Cara", "Ionescu", "carol@teamflow.local", UserRole.Employee, Password)));

         Assert.True(exception.Errors.ContainsKey("Email"));
      }

      [Fact]
      public async Task Create_WithMissingOrInvalidFields_ReturnsAnErrorPerField()   // AC-1.1.3
      {
         var exception = await Assert.ThrowsAsync<FieldValidationException>(() =>
            _service.CreateAsync(Admin(), new CreateUserCommand("  ", null, "not-an-email", UserRole.Employee, Password)));

         Assert.True(exception.Errors.ContainsKey("FirstName"));
         Assert.True(exception.Errors.ContainsKey("LastName"));
         Assert.True(exception.Errors.ContainsKey("Email"));
      }

      [Fact]
      public async Task Create_WithFirstNameOf101Chars_FailsOnFirstName()
      {
         var exception = await Assert.ThrowsAsync<FieldValidationException>(() =>
            _service.CreateAsync(Admin(), new CreateUserCommand(new string('a', 101), "Popescu", "ana@example.com", UserRole.Employee, Password)));

         Assert.True(exception.Errors.ContainsKey("FirstName"));
      }

      [Theory]
      [InlineData(UserRole.ProjectManager)]
      [InlineData(UserRole.Employee)]
      public async Task Create_WhenActorIsNotAdministrator_IsForbidden(UserRole role)   // AC-1.1.4
      {
         var actor = new Actor(Guid.NewGuid(), role);

         await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.CreateAsync(actor, new CreateUserCommand("Ana", "Popescu", "ana@example.com", UserRole.Employee, Password)));
      }

      [Fact]
      public async Task Update_WithValidData_SavesChanges()   // AC-1.2.1
      {
         var user = await AddUser();

         var updated = await _service.UpdateAsync(
            Admin(),
            user.Id,
            new UpdateUserCommand(" Maria ", " Ionescu ", " Maria@Example.com ", UserRole.ProjectManager));

         Assert.Equal("Maria", updated.FirstName);
         Assert.Equal("Ionescu", updated.LastName);
         Assert.Equal("maria@example.com", updated.Email);
         Assert.Equal(UserRole.ProjectManager, updated.Role);
         Assert.Equal(Now, updated.CreatedAt);
         Assert.True(updated.IsActive);
      }

      [Fact]
      public async Task Update_KeepingTheSameEmail_Succeeds()   // BR-U2
      {
         var user = await AddUser(email: "ana@example.com");

         var updated = await _service.UpdateAsync(
            Admin(),
            user.Id,
            new UpdateUserCommand("Ana", "Popescu", " ANA@example.com ", UserRole.Employee));

         Assert.Equal("ana@example.com", updated.Email);
      }

      [Fact]
      public async Task Update_WhenUserIsTheLastActiveAdministrator_RejectsRoleChange()   // AC-1.2.2, BR-U5
      {
         var admin = await AddUser(role: UserRole.Administrator, email: "admin@teamflow.local");

         var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            _service.UpdateAsync(
               new Actor(admin.Id, UserRole.Administrator),
               admin.Id,
               new UpdateUserCommand("Admin", "User", admin.Email, UserRole.Employee)));

         Assert.Contains("cannot change role", exception.Message);
         Assert.Equal(UserRole.Administrator, admin.Role);
      }

      [Fact]
      public async Task Update_WhenAnotherActiveAdministratorExists_AllowsRoleChange()   // BR-U5
      {
         var admin = await AddUser(role: UserRole.Administrator, email: "admin@teamflow.local");
         await AddUser(role: UserRole.Administrator, email: "admin2@teamflow.local", firstName: "Ada", lastName: "Admin");

         var updated = await _service.UpdateAsync(
            Admin(),
            admin.Id,
            new UpdateUserCommand("Admin", "User", admin.Email, UserRole.ProjectManager));

         Assert.Equal(UserRole.ProjectManager, updated.Role);
      }

      [Fact]
      public async Task Update_WhenUserDoesNotExist_IsNotFound()   // AC-1.2.3
      {
         await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.UpdateAsync(Admin(), Guid.NewGuid(), new UpdateUserCommand("Ana", "Popescu", "ana@example.com", UserRole.Employee)));
      }

      [Fact]
      public async Task Update_WhenActorIsNotAdministrator_IsForbidden()
      {
         var user = await AddUser();

         await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.UpdateAsync(
               new Actor(Guid.NewGuid(), UserRole.ProjectManager),
               user.Id,
               new UpdateUserCommand("Ana", "Popescu", user.Email, UserRole.Employee)));
      }

      [Fact]
      public async Task Deactivate_WhenUserIsActive_SetsInactive()   // AC-1.3.1
      {
         var user = await AddUser();

         await _service.DeactivateAsync(Admin(), user.Id);

         Assert.False(user.IsActive);
         var stored = await _repository.GetByIdAsync(user.Id);
         Assert.NotNull(stored);
         Assert.False(stored.IsActive);
      }

      [Fact]
      public async Task Deactivate_WhenTargetIsTheActor_IsRejected()   // AC-1.3.2, BR-U4
      {
         var admin = await AddUser(role: UserRole.Administrator, email: "admin@teamflow.local");
         await AddUser(role: UserRole.Administrator, email: "admin2@teamflow.local", firstName: "Ada", lastName: "Admin");

         var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            _service.DeactivateAsync(new Actor(admin.Id, UserRole.Administrator), admin.Id));

         Assert.Contains("own account", exception.Message);
         Assert.True(admin.IsActive);
      }

      [Fact]
      public async Task Deactivate_WhenUserIsTheLastActiveAdministrator_IsRejected()   // AC-1.3.3, BR-U5
      {
         var admin = await AddUser(role: UserRole.Administrator, email: "admin@teamflow.local");

         var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            _service.DeactivateAsync(Admin(), admin.Id));

         Assert.Contains("cannot be deactivated", exception.Message);
         Assert.True(admin.IsActive);
      }

      [Fact]
      public async Task Deactivate_WhenUserHasAssignedTasks_LeavesThoseTasksAssigned()   // AC-1.3.4, BR-U6
      {
         var user = await AddUser();
         var taskId = Guid.NewGuid();
         _repository.AssignTask(user.Id, taskId);

         await _service.DeactivateAsync(Admin(), user.Id);

         Assert.False(user.IsActive);
         Assert.Equal([taskId], _repository.AssignedTasks(user.Id));
      }

      [Fact]
      public async Task Deactivate_WhenUserIsAlreadyInactive_DoesNothing()   // BR-U7
      {
         var user = await AddUser();
         user.DeactivateUser();

         await _service.DeactivateAsync(Admin(), user.Id);

         Assert.False(user.IsActive);
      }

      [Fact]
      public async Task Deactivate_WhenUserDoesNotExist_IsNotFound()
      {
         await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.DeactivateAsync(Admin(), Guid.NewGuid()));
      }

      [Fact]
      public async Task Search_MatchesFirstNameLastNameOrEmail_IgnoringCase()   // AC-1.4.1
      {
         await AddUser(firstName: "Ana", lastName: "Popescu", email: "ana@teamflow.local");
         await AddUser(firstName: "Bob", lastName: "Marin", email: "bob@teamflow.local");
         await AddUser(firstName: "Cara", lastName: "Ionescu", email: "popescu.cara@teamflow.local");

         var byFirstName = await _service.SearchAsync(Admin(), new UserSearchQuery("ANA", null));
         var byLastName = await _service.SearchAsync(Admin(), new UserSearchQuery("marin", null));
         var byEmail = await _service.SearchAsync(Admin(), new UserSearchQuery("POPESCU.CARA", null));

         Assert.Equal(["Ana"], byFirstName.Items.Select(user => user.FirstName).ToArray());
         Assert.Equal(["Bob"], byLastName.Items.Select(user => user.FirstName).ToArray());
         Assert.Equal(["Cara"], byEmail.Items.Select(user => user.FirstName).ToArray());
      }

      [Fact]
      public async Task Search_WhenIsActiveTrue_ReturnsOnlyActiveUsers()   // AC-1.4.2
      {
         await AddUser(firstName: "Ana", lastName: "Popescu", email: "ana@teamflow.local");
         var inactive = await AddUser(firstName: "Carol", lastName: "Enache", email: "carol@teamflow.local");
         inactive.DeactivateUser();

         var page = await _service.SearchAsync(Admin(), new UserSearchQuery(null, true));

         Assert.Equal(["Ana"], page.Items.Select(user => user.FirstName).ToArray());
      }

      [Fact]
      public async Task Search_SortsByLastNameThenFirstName_AndPages()   // AC-1.4.3, AC-PG-1, AC-PG-3
      {
         await AddUser(firstName: "Zoe", lastName: "Alpha", email: "zoe@teamflow.local");
         await AddUser(firstName: "Ann", lastName: "Alpha", email: "ann@teamflow.local");
         await AddUser(firstName: "Bea", lastName: "Zeta", email: "bea@teamflow.local");

         var page = await _service.SearchAsync(Admin(), new UserSearchQuery(null, null));

         Assert.Equal(1, page.Page);
         Assert.Equal(20, page.PageSize);
         Assert.Equal(3, page.TotalCount);
         Assert.Equal(1, page.TotalPages);
         Assert.Equal(["Ann", "Zoe", "Bea"], page.Items.Select(user => user.FirstName).ToArray());
      }

      [Fact]
      public async Task Search_ResponseHasNoIdentitySecrets()   // AC-1.4.4
      {
         await AddUser();

         var page = await _service.SearchAsync(Admin(), new UserSearchQuery(null, null));
         var propertyNames = page.Items.Single().GetType().GetProperties().Select(property => property.Name);

         Assert.DoesNotContain(propertyNames, name =>
            name.Contains("Password", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Hash", StringComparison.OrdinalIgnoreCase)
            || name.Contains("SecurityStamp", StringComparison.OrdinalIgnoreCase));
      }

      [Fact]
      public async Task Search_WhenPageIsBeyondTheLast_ReturnsEmptyItemsAndTotalCount()   // AC-PG-4
      {
         for (var index = 0; index < 45; index++)
         {
            await AddUser(firstName: $"User{index:00}", lastName: "List", email: $"user{index:00}@teamflow.local");
         }

         var page = await _service.SearchAsync(Admin(), new UserSearchQuery(null, null, Page: 3, PageSize: 20));

         Assert.Equal(5, page.Items.Count);
         Assert.Equal(45, page.TotalCount);
         Assert.Equal(3, page.TotalPages);
         Assert.Equal(3, page.Page);
         Assert.Equal(20, page.PageSize);

         var beyond = await _service.SearchAsync(Admin(), new UserSearchQuery(null, null, Page: 4, PageSize: 20));

         Assert.Empty(beyond.Items);
         Assert.Equal(45, beyond.TotalCount);
         Assert.Equal(3, beyond.TotalPages);
      }

      [Fact]
      public async Task Search_AppliesPagingAfterFiltering()   // AC-PG-5
      {
         for (var index = 0; index < 25; index++)
         {
            await AddUser(firstName: "Match", lastName: $"Person{index:00}", email: $"match{index:00}@teamflow.local");
         }

         await AddUser(firstName: "Other", lastName: "Person", email: "other@teamflow.local");

         var page = await _service.SearchAsync(Admin(), new UserSearchQuery("match", null, Page: 2, PageSize: 20));

         Assert.Equal(5, page.Items.Count);
         Assert.Equal(25, page.TotalCount);
         Assert.All(page.Items, user => Assert.Equal("Match", user.FirstName));
      }

      [Theory]
      [InlineData(0, 20, "Page")]
      [InlineData(1, 0, "PageSize")]
      [InlineData(1, 101, "PageSize")]
      public async Task Search_WithInvalidPaging_FailsValidation(int page, int pageSize, string field)   // AC-PG-1, AC-PG-2
      {
         var exception = await Assert.ThrowsAsync<FieldValidationException>(() =>
            _service.SearchAsync(Admin(), new UserSearchQuery(null, null, page, pageSize)));

         Assert.True(exception.Errors.ContainsKey(field));
      }

      [Fact]
      public async Task Search_WhenActorIsProjectManager_IsAllowed()
      {
         await AddUser();

         var page = await _service.SearchAsync(new Actor(Guid.NewGuid(), UserRole.ProjectManager), new UserSearchQuery(null, null));

         Assert.Single(page.Items);
      }

      [Fact]
      public async Task Search_WhenActorIsEmployee_IsForbidden()
      {
         await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.SearchAsync(new Actor(Guid.NewGuid(), UserRole.Employee), new UserSearchQuery(null, null)));
      }

      [Fact]
      public async Task Get_WhenUserExists_ReturnsProfile()
      {
         var user = await AddUser();

         var dto = await _service.GetAsync(Admin(), user.Id);

         Assert.Equal(user.Id, dto.Id);
         Assert.Equal("ana@example.com", dto.Email);
      }

      [Fact]
      public async Task Get_WhenUserDoesNotExist_IsNotFound()
      {
         await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(Admin(), Guid.NewGuid()));
      }

      [Fact]
      public async Task Get_WhenActorIsEmployee_IsForbidden()
      {
         var user = await AddUser();

         await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.GetAsync(new Actor(Guid.NewGuid(), UserRole.Employee), user.Id));
      }

      private static Actor Admin() => new(Guid.NewGuid(), UserRole.Administrator);

      private async Task<User> AddUser(
         string firstName = "Ana",
         string lastName = "Popescu",
         string email = "ana@example.com",
         UserRole role = UserRole.Employee)
      {
         var user = new User(firstName, lastName, email, role, Now);
         await _repository.AddAsync(user);
         return user;
      }
   }
}
