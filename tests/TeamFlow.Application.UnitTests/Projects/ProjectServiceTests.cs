using TeamFlow.Application.Authorization;
using TeamFlow.Application.Exceptions;
using TeamFlow.Application.Projects;
using TeamFlow.Application.UnitTests.Fakes;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;
using TeamFlow.Domain.Exceptions;

namespace TeamFlow.Application.UnitTests.Projects
{
   public class ProjectServiceTests
   {
      private static readonly DateTime CreatedAt = new(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc);
      private static readonly DateTime Now = new(2026, 11, 23, 10, 0, 0, DateTimeKind.Utc);
      private static readonly DateTime Start = new(2026, 12, 1);

      private readonly InMemoryProjectRepository _repository = new();
      private readonly ProjectService _service;

      public ProjectServiceTests()
      {
         _service = new ProjectService(
            _repository,
            new InMemoryUserRepository(),
            new InMemoryTaskRepository(),
            new FixedClock(Now));
      }

      [Theory]
      [InlineData(UserRole.ProjectManager)]
      [InlineData(UserRole.Administrator)]
      public async Task Create_WithValidData_SavesPlannedProjectWithCreatorAsMember(UserRole role)   // AC-2.1.1, BR-P3, BR-P4
      {
         var actor = NewActor(role);

         var created = await _service.CreateAsync(
            actor,
            new CreateProjectCommand("  Website  ", " Redesign ", Start, Start.AddDays(30)));

         Assert.Equal("Website", created.Name);
         Assert.Equal("Redesign", created.Description);
         Assert.Equal(Start, created.StartDate);
         Assert.Equal(Start.AddDays(30), created.EndDate);
         Assert.Equal(ProjectStatus.Planned, created.Status);
         Assert.Equal(actor.UserId, created.CreatedByUserId);
         Assert.Equal(Now, created.CreatedAt);

         var stored = Assert.Single(_repository.Projects);
         Assert.Equal(created.Id, stored.Id);
         Assert.True(stored.IsMember(actor.UserId));
      }

      [Fact]
      public async Task Create_SavesProjectAndMemberOnce()   // AC-2.1.5: the transaction itself needs a database test
      {
         await _service.CreateAsync(NewActor(UserRole.ProjectManager), new CreateProjectCommand("Website", null, Start, null));

         Assert.Equal(1, _repository.SaveCount);
      }

      [Theory]
      [InlineData("")]
      [InlineData("   ")]
      [InlineData(null)]
      public async Task Create_WithEmptyName_FailsOnName(string? name)   // AC-2.1.2
      {
         await AssertCreateFailsOn("Name", new CreateProjectCommand(name, null, Start, null));
      }

      [Fact]
      public async Task Create_WithNameOf201Chars_FailsOnName()   // BR-P1
      {
         await AssertCreateFailsOn("Name", new CreateProjectCommand(new string('a', 201), null, Start, null));
      }

      [Fact]
      public async Task Create_WithDescriptionOf4001Chars_FailsOnDescription()
      {
         await AssertCreateFailsOn("Description", new CreateProjectCommand("Website", new string('a', 4001), Start, null));
      }

      [Fact]
      public async Task Create_WithoutStartDate_FailsOnStartDate()
      {
         await AssertCreateFailsOn("StartDate", new CreateProjectCommand("Website", null, null, null));
      }

      [Fact]
      public async Task Create_WithEndDateBeforeStartDate_FailsOnEndDate()   // AC-2.1.3
      {
         await AssertCreateFailsOn("EndDate", new CreateProjectCommand("Website", null, Start, Start.AddDays(-1)));
      }

      [Fact]
      public async Task Create_WithSeveralInvalidFields_ReturnsAnErrorPerField()
      {
         var exception = await Assert.ThrowsAsync<FieldValidationException>(() =>
            _service.CreateAsync(
               NewActor(UserRole.ProjectManager),
               new CreateProjectCommand(" ", new string('a', 4001), Start, Start.AddDays(-1))));

         Assert.Equal(["Description", "EndDate", "Name"], exception.Errors.Keys.Order());
      }

      [Fact]
      public async Task Create_WhenActorIsEmployee_IsForbidden()   // AC-2.1.4
      {
         await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.CreateAsync(NewActor(UserRole.Employee), new CreateProjectCommand("Website", null, Start, null)));

         Assert.Empty(_repository.Projects);
      }

      [Fact]
      public async Task Update_WhenActorIsManagerAndMember_SavesChanges()   // AC-2.2.1
      {
         var manager = NewActor(UserRole.ProjectManager);
         var project = await AddProject(manager);

         var updated = await _service.UpdateAsync(
            manager,
            project.Id,
            new UpdateProjectCommand(" Website v2 ", "New", Start.AddDays(1), Start.AddDays(10), ProjectStatus.Active));

         Assert.Equal("Website v2", updated.Name);
         Assert.Equal("New", updated.Description);
         Assert.Equal(Start.AddDays(1), updated.StartDate);
         Assert.Equal(Start.AddDays(10), updated.EndDate);
         Assert.Equal(ProjectStatus.Active, updated.Status);
         Assert.Equal(Now, updated.UpdatedAt);
         Assert.Equal(1, _repository.SaveCount);
      }

      [Fact]
      public async Task Update_WhenActorIsAdministratorButNotMember_SavesChanges()   // AC-2.2.1
      {
         var project = await AddProject(NewActor(UserRole.ProjectManager));

         await _service.UpdateAsync(NewActor(UserRole.Administrator), project.Id, ValidUpdate());

         Assert.Equal("Website v2", project.Name);
         Assert.Equal(1, _repository.SaveCount);
      }

      [Theory]
      [InlineData(UserRole.ProjectManager)]
      [InlineData(UserRole.Employee)]
      public async Task Update_WhenActorIsNotMember_FailsExactlyLikeAMissingProject(UserRole role)   // AC-2.2.2, §4
      {
         var project = await AddProject(NewActor(UserRole.ProjectManager));

         var exception = await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.UpdateAsync(NewActor(role), project.Id, ValidUpdate()));

         var missingId = Guid.NewGuid();
         var missing = await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.UpdateAsync(NewActor(role), missingId, ValidUpdate()));

         Assert.Equal(
            missing.Message.Replace(missingId.ToString(), "id"),
            exception.Message.Replace(project.Id.ToString(), "id"));
         AssertUnchanged(project);
      }

      [Fact]
      public async Task Update_WhenActorIsEmployeeMember_IsForbidden()   // BR-P5, §4
      {
         var employee = new User("Ana", "Popescu", "ana@example.com", UserRole.Employee, CreatedAt);
         var project = await AddProject(NewActor(UserRole.ProjectManager));
         project.AddMember(employee, CreatedAt);

         await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.UpdateAsync(new Actor(employee.Id, employee.Role), project.Id, ValidUpdate()));

         AssertUnchanged(project);
      }

      [Fact]
      public async Task Update_WhenProjectIsArchived_IsRejected()   // AC-2.2.3, BR-P7
      {
         var manager = NewActor(UserRole.ProjectManager);
         var project = await AddProject(manager, ProjectStatus.Completed);
         project.Archive(CreatedAt);

         await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.UpdateAsync(manager, project.Id, ValidUpdate()));

         Assert.Equal("Website", project.Name);
         Assert.Equal(0, _repository.SaveCount);
      }

      [Fact]
      public async Task Update_ToArchived_IsRejectedAndChangesNothing()   // AC-2.2.1, BR-P9
      {
         var manager = NewActor(UserRole.ProjectManager);
         var project = await AddProject(manager);

         await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.UpdateAsync(manager, project.Id, ValidUpdate() with { Status = ProjectStatus.Archived }));

         AssertUnchanged(project);
      }

      [Fact]
      public async Task Update_WithInvalidFields_ReturnsAnErrorPerFieldAndChangesNothing()
      {
         var manager = NewActor(UserRole.ProjectManager);
         var project = await AddProject(manager);

         var exception = await Assert.ThrowsAsync<FieldValidationException>(() =>
            _service.UpdateAsync(manager, project.Id, new UpdateProjectCommand(null, null, null, null, (ProjectStatus)99)));

         Assert.Equal(["Name", "StartDate", "Status"], exception.Errors.Keys.Order());
         AssertUnchanged(project);
      }

      [Theory]
      [InlineData(true)]
      [InlineData(false)]
      public async Task Archive_WhenCompleted_SetsStatusToArchived(bool asAdministrator)   // AC-2.3.1
      {
         var manager = NewActor(UserRole.ProjectManager);
         var project = await AddProject(manager, ProjectStatus.Completed);

         await _service.ArchiveAsync(asAdministrator ? NewActor(UserRole.Administrator) : manager, project.Id);

         Assert.Equal(ProjectStatus.Archived, project.Status);
         Assert.Equal(Now, project.UpdatedAt);
         Assert.Equal(1, _repository.SaveCount);
      }

      [Theory]
      [InlineData(ProjectStatus.Planned)]
      [InlineData(ProjectStatus.Active)]
      [InlineData(ProjectStatus.OnHold)]
      public async Task Archive_WhenNotCompleted_IsRejected(ProjectStatus status)   // AC-2.3.2, BR-P6
      {
         var manager = NewActor(UserRole.ProjectManager);
         var project = await AddProject(manager, status);

         await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ArchiveAsync(manager, project.Id));

         Assert.Equal(status, project.Status);
         Assert.Equal(0, _repository.SaveCount);
      }

      [Fact]
      public async Task Archive_WhenActorIsNotMember_IsNotFound()   // BR-P5, §4
      {
         var project = await AddProject(NewActor(UserRole.ProjectManager), ProjectStatus.Completed);

         await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.ArchiveAsync(NewActor(UserRole.ProjectManager), project.Id));

         Assert.Equal(ProjectStatus.Completed, project.Status);
      }

      [Fact]
      public async Task Archive_WhenProjectDoesNotExist_IsNotFound()
      {
         await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.ArchiveAsync(NewActor(UserRole.Administrator), Guid.NewGuid()));
      }

      [Fact]
      public async Task Archive_WhenActorIsEmployeeMember_IsForbidden()   // BR-P5, §4
      {
         var employee = new User("Ana", "Popescu", "ana@example.com", UserRole.Employee, CreatedAt);
         var project = await AddProject(NewActor(UserRole.ProjectManager), ProjectStatus.Completed);
         project.AddMember(employee, CreatedAt);

         await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.ArchiveAsync(new Actor(employee.Id, employee.Role), project.Id));

         Assert.Equal(ProjectStatus.Completed, project.Status);
      }

      private static Actor NewActor(UserRole role) => new(Guid.NewGuid(), role);

      private static UpdateProjectCommand ValidUpdate()
         => new("Website v2", null, Start, null, ProjectStatus.Active);

      private async Task<Project> AddProject(Actor creator, ProjectStatus status = ProjectStatus.Planned)
      {
         var project = new Project("Website", null, Start, null, creator.UserId, CreatedAt);
         project.ChangeStatus(status, CreatedAt);
         await _repository.AddAsync(project);
         return project;
      }

      private void AssertUnchanged(Project project)
      {
         Assert.Equal("Website", project.Name);
         Assert.Equal(ProjectStatus.Planned, project.Status);
         Assert.Equal(CreatedAt, project.UpdatedAt);
         Assert.Equal(0, _repository.SaveCount);
      }

      private async Task AssertCreateFailsOn(string field, CreateProjectCommand command)
      {
         var exception = await Assert.ThrowsAsync<FieldValidationException>(() =>
            _service.CreateAsync(NewActor(UserRole.ProjectManager), command));

         Assert.Equal(field, Assert.Single(exception.Errors).Key);
         Assert.Empty(_repository.Projects);
      }
   }
}
