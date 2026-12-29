using TeamFlow.Application.Authorization;
using TeamFlow.Application.Exceptions;
using TeamFlow.Application.Projects;
using TeamFlow.Application.UnitTests.Fakes;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;
using TeamFlow.Domain.Exceptions;

namespace TeamFlow.Application.UnitTests.Projects
{
   public class ProjectServiceMemberTests
   {
      private static readonly DateTime CreatedAt = new(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc);
      private static readonly DateTime Now = new(2026, 11, 23, 10, 0, 0, DateTimeKind.Utc);

      private readonly InMemoryProjectRepository _projects = new();
      private readonly InMemoryUserRepository _users = new();
      private readonly InMemoryTaskRepository _tasks = new();
      private readonly ProjectService _service;

      private readonly Actor _manager = NewActor(UserRole.ProjectManager);

      public ProjectServiceMemberTests()
      {
         _service = new ProjectService(_projects, _users, _tasks, new FixedClock(Now));
      }

      [Theory]
      [InlineData(true)]
      [InlineData(false)]
      public async Task AddMember_WithActiveUser_SavesMember(bool asAdministrator)   // AC-2.4.1, BR-P5
      {
         var project = await AddProject();
         var user = await AddUser();

         await _service.AddMemberAsync(asAdministrator ? NewActor(UserRole.Administrator) : _manager, project.Id, user.Id);

         var member = Assert.Single(project.Members, m => m.UserId == user.Id);
         Assert.Equal(Now, member.JoinedAt);
         Assert.Equal(1, _projects.SaveCount);
      }

      [Fact]
      public async Task AddMember_WithInactiveUser_IsRejected()   // AC-2.4.2, BR-P10
      {
         var project = await AddProject();
         var user = await AddUser();
         user.DeactivateUser();

         var exception = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.AddMemberAsync(_manager, project.Id, user.Id));

         Assert.Contains("active", exception.Message);
         Assert.False(project.IsMember(user.Id));
         Assert.Equal(0, _projects.SaveCount);
      }

      [Fact]
      public async Task AddMember_WhenAlreadyMember_IsRejected()   // AC-2.4.3, BR-P11
      {
         var user = await AddUser();
         var project = await AddProject(user);

         var exception = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.AddMemberAsync(_manager, project.Id, user.Id));

         Assert.Contains("already a member", exception.Message);
         Assert.Single(project.Members, m => m.UserId == user.Id);
         Assert.Equal(0, _projects.SaveCount);
      }

      [Fact]
      public async Task AddMember_WhenUserDoesNotExist_IsNotFound()
      {
         var project = await AddProject();

         await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.AddMemberAsync(_manager, project.Id, Guid.NewGuid()));

         Assert.Equal(0, _projects.SaveCount);
      }

      [Fact]
      public async Task RemoveMember_WithoutOpenTasks_SavesRemoval()   // US-2.4
      {
         var user = await AddUser();
         var project = await AddProject(user);

         await _service.RemoveMemberAsync(_manager, project.Id, user.Id);

         Assert.False(project.IsMember(user.Id));
         Assert.Equal(1, _projects.SaveCount);
      }

      [Fact]
      public async Task RemoveMember_WithOpenTasks_IsRejectedWithReassignMessage()   // AC-2.4.4, BR-P12
      {
         var user = await AddUser();
         var project = await AddProject(user);
         AddTask(project, user);

         var exception = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.RemoveMemberAsync(_manager, project.Id, user.Id));

         Assert.Contains("Reassign", exception.Message);
         Assert.True(project.IsMember(user.Id));
         Assert.Equal(0, _projects.SaveCount);
      }

      [Fact]
      public async Task RemoveMember_IgnoresTasksThatAreNotOpenInThisProject()   // BR-P12
      {
         var user = await AddUser();
         var project = await AddProject(user);
         var other = await AddUser("bob@example.com");
         project.AddMember(other, CreatedAt);
         AddTask(project, user).ChangeStatus(project, TaskItemStatus.Done, CreatedAt);
         AddTask(project, user).ArchiveTask(project, CreatedAt);
         AddTask(project, other);
         AddTask(await AddProject(user), user);

         await _service.RemoveMemberAsync(_manager, project.Id, user.Id);

         Assert.False(project.IsMember(user.Id));
      }

      [Fact]
      public async Task RemoveMember_WhenCreator_IsRejected()   // AC-2.4.5, BR-P13
      {
         var project = await AddProject();

         var exception = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.RemoveMemberAsync(_manager, project.Id, _manager.UserId));

         Assert.Contains("creator", exception.Message);
         Assert.True(project.IsMember(_manager.UserId));
         Assert.Equal(0, _projects.SaveCount);
      }

      [Fact]
      public async Task RemoveMember_WhenUserIsNotMember_IsNotFound()
      {
         var project = await AddProject();
         var user = await AddUser();

         await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.RemoveMemberAsync(_manager, project.Id, user.Id));

         Assert.Equal(0, _projects.SaveCount);
      }

      [Fact]
      public async Task AddAndRemoveMember_WhenProjectIsArchived_AreRejected()   // BR-P7
      {
         var member = await AddUser();
         var other = await AddUser("bob@example.com");
         var project = await AddProject(member);
         project.ChangeStatus(ProjectStatus.Completed, CreatedAt);
         project.Archive(CreatedAt);

         await Assert.ThrowsAsync<BusinessRuleException>(() => _service.AddMemberAsync(_manager, project.Id, other.Id));
         await Assert.ThrowsAsync<BusinessRuleException>(() => _service.RemoveMemberAsync(_manager, project.Id, member.Id));

         Assert.True(project.IsMember(member.Id));
         Assert.False(project.IsMember(other.Id));
         Assert.Equal(0, _projects.SaveCount);
      }

      [Fact]
      public async Task AddAndRemoveMember_WhenActorIsNotMember_AreNotFound()   // BR-P5, §4
      {
         var member = await AddUser();
         var other = await AddUser("bob@example.com");
         var project = await AddProject(member);
         var outsider = NewActor(UserRole.ProjectManager);

         await Assert.ThrowsAsync<NotFoundException>(() => _service.AddMemberAsync(outsider, project.Id, other.Id));
         await Assert.ThrowsAsync<NotFoundException>(() => _service.RemoveMemberAsync(outsider, project.Id, member.Id));

         Assert.True(project.IsMember(member.Id));
         Assert.False(project.IsMember(other.Id));
      }

      [Fact]
      public async Task AddAndRemoveMember_WhenActorIsEmployeeMember_AreForbidden()   // BR-P5, §4
      {
         var member = await AddUser();
         var other = await AddUser("bob@example.com");
         var project = await AddProject(member);
         var employee = new Actor(member.Id, member.Role);

         await Assert.ThrowsAsync<ForbiddenException>(() => _service.AddMemberAsync(employee, project.Id, other.Id));
         await Assert.ThrowsAsync<ForbiddenException>(() => _service.RemoveMemberAsync(employee, project.Id, member.Id));

         Assert.True(project.IsMember(member.Id));
         Assert.False(project.IsMember(other.Id));
      }

      private static Actor NewActor(UserRole role) => new(Guid.NewGuid(), role);

      private async Task<User> AddUser(string email = "ana@example.com")
      {
         var user = new User("Ana", "Popescu", email, UserRole.Employee, CreatedAt);
         await _users.AddAsync(user);
         return user;
      }

      private async Task<Project> AddProject(User? member = null)
      {
         var project = new Project("Website", null, new DateTime(2026, 12, 1), null, _manager.UserId, CreatedAt);
         if (member is not null)
         {
            project.AddMember(member, CreatedAt);
         }

         await _projects.AddAsync(project);
         return project;
      }

      private TaskItem AddTask(Project project, User assignee)
      {
         var task = new TaskItem(project, "Write tests", null, _manager.UserId, null, CreatedAt);
         task.AssignToUser(project, assignee, CreatedAt);
         _tasks.Add(task);
         return task;
      }
   }
}
