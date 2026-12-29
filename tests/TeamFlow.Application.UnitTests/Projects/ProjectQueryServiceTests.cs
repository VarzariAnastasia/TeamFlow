using TeamFlow.Application.Authorization;
using TeamFlow.Application.Exceptions;
using TeamFlow.Application.Projects;
using TeamFlow.Application.UnitTests.Fakes;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.UnitTests.Projects
{
   public class ProjectQueryServiceTests
   {
      private static readonly DateTime Now = new(2026, 11, 23, 10, 0, 0, DateTimeKind.Utc);
      private static readonly DateTime Start = new(2026, 12, 1);

      private static readonly Actor Admin = new(Guid.NewGuid(), UserRole.Administrator);

      private readonly InMemoryProjectRepository _projects = new();
      private readonly InMemoryUserRepository _users = new();
      private readonly InMemoryTaskRepository _tasks = new();
      private readonly ProjectQueryService _service;

      public ProjectQueryServiceTests()
      {
         _service = new ProjectQueryService(new InMemoryProjectReader(_projects, _users, _tasks));
      }

      [Fact]
      public async Task Search_AsAdministrator_ReturnsAllProjects()   // AC-2.5.1
      {
         await AddProject("Website", await AddUser("Paul"));
         await AddProject("Mobile", await AddUser("Maria"));

         var result = await _service.SearchAsync(Admin, new ProjectSearchQuery(null, null));

         Assert.Equal(["Mobile", "Website"], result.Items.Select(item => item.Name));
      }

      [Theory]
      [InlineData(UserRole.ProjectManager)]
      [InlineData(UserRole.Employee)]
      public async Task Search_AsNonAdministrator_ReturnsOnlyOwnProjects(UserRole role)   // AC-2.5.1
      {
         var creator = await AddUser("Paul");
         var user = await AddUser("Ana", role);
         await AddProject("Website", creator, member: user);
         await AddProject("Mobile", creator);

         var result = await _service.SearchAsync(ActorFor(user), new ProjectSearchQuery(null, null));

         Assert.Equal("Website", Assert.Single(result.Items).Name);
         Assert.Equal(1, result.TotalCount);
      }

      [Fact]
      public async Task Search_WithoutStatus_ExcludesOnlyArchivedProjects()   // AC-2.5.2
      {
         var creator = await AddUser("Paul");
         foreach (var status in Enum.GetValues<ProjectStatus>())
         {
            await AddProject(status.ToString(), creator, status);
         }

         var result = await _service.SearchAsync(Admin, new ProjectSearchQuery(null, null));

         Assert.Equal(
            [ProjectStatus.Planned, ProjectStatus.Active, ProjectStatus.OnHold, ProjectStatus.Completed],
            result.Items.Select(item => item.Status).Order());
      }

      [Theory]
      [InlineData(ProjectStatus.Active)]
      [InlineData(ProjectStatus.Archived)]
      public async Task Search_WithStatus_ReturnsOnlyThatStatus(ProjectStatus status)   // AC-2.5.2
      {
         var creator = await AddUser("Paul");
         await AddProject("Planned", creator);
         await AddProject("Active", creator, ProjectStatus.Active);
         await AddProject("Archived", creator, ProjectStatus.Archived);

         var result = await _service.SearchAsync(Admin, new ProjectSearchQuery(null, status));

         Assert.Equal(status, Assert.Single(result.Items).Status);
      }

      [Fact]
      public async Task Search_ByName_TrimsAndIgnoresCase()   // AC-2.5.2
      {
         var creator = await AddUser("Paul");
         await AddProject("Website Redesign", creator);
         await AddProject("Mobile", creator);

         var result = await _service.SearchAsync(Admin, new ProjectSearchQuery("  REDESIGN ", null));

         Assert.Equal("Website Redesign", Assert.Single(result.Items).Name);
      }

      [Fact]
      public async Task Search_ReturnsDatesMemberCountAndCompletion()   // AC-2.5.3, BR-P14
      {
         var project = await AddProject("Website", await AddUser("Paul"), member: await AddUser("Ana"));
         AddTask(project, TaskItemStatus.Done);
         AddTask(project, TaskItemStatus.Done);
         AddTask(project, TaskItemStatus.InProgress);
         AddTask(project, TaskItemStatus.ToDo).ArchiveTask(project, Now);

         var item = Assert.Single((await _service.SearchAsync(Admin, new ProjectSearchQuery(null, null))).Items);

         Assert.Equal(project.Id, item.Id);
         Assert.Equal(Start, item.StartDate);
         Assert.Equal(Start.AddDays(30), item.EndDate);
         Assert.Equal(2, item.MemberCount);
         Assert.Equal(66, item.CompletionPercentage);
      }

      [Fact]
      public async Task Search_ReturnsRequestedPageWithTotals()   // AC-2.5.4, AC-PG-3
      {
         var creator = await AddUser("Paul");
         foreach (var name in new[] { "C", "A", "E", "B", "D" })
         {
            await AddProject(name, creator);
         }

         var result = await _service.SearchAsync(Admin, new ProjectSearchQuery(null, null, Page: 2, PageSize: 2));

         Assert.Equal(["C", "D"], result.Items.Select(item => item.Name));
         Assert.Equal(5, result.TotalCount);
         Assert.Equal(3, result.TotalPages);
      }

      [Fact]
      public async Task Search_BeyondLastPage_ReturnsNoItemsWithTotalCount()   // AC-PG-4
      {
         await AddProject("Website", await AddUser("Paul"));

         var result = await _service.SearchAsync(Admin, new ProjectSearchQuery(null, null, Page: 9));

         Assert.Empty(result.Items);
         Assert.Equal(1, result.TotalCount);
      }

      [Theory]
      [InlineData(0, 20, "Page")]
      [InlineData(1, 0, "PageSize")]
      [InlineData(1, 101, "PageSize")]
      public async Task Search_WithInvalidPaging_FailsOnField(int page, int pageSize, string field)   // AC-PG-1, AC-PG-2
      {
         var exception = await Assert.ThrowsAsync<FieldValidationException>(() =>
            _service.SearchAsync(Admin, new ProjectSearchQuery(null, null, page, pageSize)));

         Assert.Equal(field, Assert.Single(exception.Errors).Key);
      }

      [Fact]
      public async Task Search_WithUndefinedStatus_FailsOnStatus()
      {
         var exception = await Assert.ThrowsAsync<FieldValidationException>(() =>
            _service.SearchAsync(Admin, new ProjectSearchQuery(null, (ProjectStatus)99)));

         Assert.Equal("Status", Assert.Single(exception.Errors).Key);
      }

      [Fact]
      public async Task Get_AsMember_ReturnsDetailsMembersAndTaskCounts()   // AC-2.6.1
      {
         var creator = await AddUser("Paul", UserRole.ProjectManager);
         var member = await AddUser("Ana");
         var project = await AddProject("Website", creator, member: member);
         AddTask(project, TaskItemStatus.ToDo);
         AddTask(project, TaskItemStatus.Done);
         AddTask(project, TaskItemStatus.Done);
         AddTask(project, TaskItemStatus.InReview).ArchiveTask(project, Now);

         var details = await _service.GetAsync(ActorFor(member), project.Id);

         Assert.Equal("Website", details.Name);
         Assert.Equal("Description", details.Description);
         Assert.Equal(Start, details.StartDate);
         Assert.Equal(Start.AddDays(30), details.EndDate);
         Assert.Equal(ProjectStatus.Planned, details.Status);
         Assert.Equal("Paul Popescu", details.CreatedByName);
         Assert.Equal(
            [
               new ProjectMemberDto(member.Id, "Ana Popescu", UserRole.Employee),
               new ProjectMemberDto(creator.Id, "Paul Popescu", UserRole.ProjectManager)
            ],
            details.Members);
         Assert.Equal(
            [
               new TaskStatusCountDto(TaskItemStatus.ToDo, 1),
               new TaskStatusCountDto(TaskItemStatus.InProgress, 0),
               new TaskStatusCountDto(TaskItemStatus.InReview, 0),
               new TaskStatusCountDto(TaskItemStatus.Done, 2)
            ],
            details.TaskCounts);
         Assert.Equal(66, details.CompletionPercentage);
      }

      [Fact]
      public async Task Get_WithoutTasks_HasZeroCompletion()   // BR-P14
      {
         var project = await AddProject("Website", await AddUser("Paul"));

         var details = await _service.GetAsync(Admin, project.Id);

         Assert.Equal(0, details.CompletionPercentage);
         Assert.All(details.TaskCounts, count => Assert.Equal(0, count.Count));
      }

      [Theory]
      [InlineData(UserRole.ProjectManager)]
      [InlineData(UserRole.Employee)]
      public async Task Get_WhenActorIsNotMember_IsNotFound(UserRole role)   // AC-2.6.2
      {
         var project = await AddProject("Website", await AddUser("Paul"));

         await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.GetAsync(new Actor(Guid.NewGuid(), role), project.Id));
      }

      [Fact]
      public async Task Get_WhenProjectDoesNotExist_IsNotFound()
      {
         await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(Admin, Guid.NewGuid()));
      }

      private static Actor ActorFor(User user) => new(user.Id, user.Role);

      private async Task<User> AddUser(string firstName, UserRole role = UserRole.Employee)
      {
         var user = new User(firstName, "Popescu", $"{firstName}@example.com", role, Now);
         await _users.AddAsync(user);
         return user;
      }

      private async Task<Project> AddProject(
         string name,
         User creator,
         ProjectStatus status = ProjectStatus.Planned,
         User? member = null)
      {
         var project = new Project(name, "Description", Start, Start.AddDays(30), creator.Id, Now);
         if (member is not null)
         {
            project.AddMember(member, Now);
         }

         if (status == ProjectStatus.Archived)
         {
            project.ChangeStatus(ProjectStatus.Completed, Now);
            project.Archive(Now);
         }
         else
         {
            project.ChangeStatus(status, Now);
         }

         await _projects.AddAsync(project);
         return project;
      }

      private TaskItem AddTask(Project project, TaskItemStatus status)
      {
         var task = new TaskItem(project, "Write tests", null, project.CreatedByUserId, null, Now);
         task.ChangeStatus(project, status, Now);
         _tasks.Add(task);
         return task;
      }
   }
}
