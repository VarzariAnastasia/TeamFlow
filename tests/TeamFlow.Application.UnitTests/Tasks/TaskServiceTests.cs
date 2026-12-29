using TeamFlow.Application.Authorization;
using TeamFlow.Application.Exceptions;
using TeamFlow.Application.Tasks;
using TeamFlow.Application.UnitTests.Fakes;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;
using TeamFlow.Domain.Exceptions;

namespace TeamFlow.Application.UnitTests.Tasks
{
   public class TaskServiceTests
   {
      private static readonly DateTime CreatedAt = new(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc);
      private static readonly DateTime Now = new(2026, 11, 23, 10, 0, 0, DateTimeKind.Utc);
      private static readonly DateOnly Today = DateOnly.FromDateTime(Now);
      private static readonly Actor Admin = new(Guid.NewGuid(), UserRole.Administrator);
      private static readonly Actor Outsider = new(Guid.NewGuid(), UserRole.ProjectManager);

      private readonly InMemoryTaskRepository _tasks = new();
      private readonly InMemoryProjectRepository _projects = new();
      private readonly InMemoryUserRepository _users = new();
      private readonly TaskService _service;

      private readonly Actor _manager = new(Guid.NewGuid(), UserRole.ProjectManager);
      private readonly User _ana = NewUser("Ana");
      private readonly User _bob = NewUser("Bob");
      private readonly Project _project;

      public TaskServiceTests()
      {
         _service = new TaskService(_tasks, _projects, _users, new FixedClock(Now));
         _project = new Project("Website", null, CreatedAt, null, _manager.UserId, CreatedAt);
         _project.AddMember(_ana, CreatedAt);
         _projects.AddAsync(_project);
         _users.AddAsync(_ana);
         _users.AddAsync(_bob);
      }

      private Actor Ana => new(_ana.Id, _ana.Role);

      [Fact]
      public async Task Create_WithOnlyATitle_UsesTheDefaults()   // AC-3.1.1, BR-T3
      {
         var task = await _service.CreateAsync(_manager, new CreateTaskCommand(_project.Id, " Write tests ", null, null, null, null));

         Assert.Equal("Write tests", task.Title);
         Assert.Equal(_project.Id, task.ProjectId);
         Assert.Equal(TaskItemStatus.ToDo, task.Status);
         Assert.Equal(TaskPriority.Medium, task.Priority);
         Assert.Equal(_manager.UserId, task.CreatedByUserId);
         Assert.Null(task.AssignedToUserId);
         Assert.Equal(Now, task.CreatedAt);
         Assert.Equal(task.Id, Assert.Single(_tasks.Tasks).Id);
         Assert.Equal(1, _tasks.SaveCount);
      }

      [Fact]
      public async Task Create_WithAllFields_SetsThem()   // AC-3.2.1; due today is allowed (BR-T5)
      {
         var task = await _service.CreateAsync(
            Admin,
            new CreateTaskCommand(_project.Id, "Write tests", " Details ", _ana.Id, TaskPriority.High, Today));

         Assert.Equal("Details", task.Description);
         Assert.Equal(_ana.Id, task.AssignedToUserId);
         Assert.Equal(TaskPriority.High, task.Priority);
         Assert.Equal(Today, task.DueDate);
      }

      [Fact]
      public async Task Create_WithInvalidFields_ReturnsAnErrorPerField()   // AC-3.1.2, AC-3.1.3
      {
         var exception = await Assert.ThrowsAsync<FieldValidationException>(() => _service.CreateAsync(
            _manager,
            new CreateTaskCommand(_project.Id, " ", new string('a', 4001), null, (TaskPriority)99, Today.AddDays(-1))));

         Assert.Equal(["Description", "DueDate", "Priority", "Title"], exception.Errors.Keys.Order());
         Assert.Empty(_tasks.Tasks);
      }

      [Fact]
      public async Task Create_WithoutProject_FailsOnProject()
      {
         var exception = await Assert.ThrowsAsync<FieldValidationException>(() =>
            _service.CreateAsync(_manager, new CreateTaskCommand(null, "Write tests", null, null, null, null)));

         Assert.Equal("ProjectId", Assert.Single(exception.Errors).Key);
      }

      [Fact]
      public async Task Create_WhenProjectIsArchived_IsRejected()   // AC-3.1.4, BR-P8
      {
         ArchiveProject();

         await Assert.ThrowsAsync<BusinessRuleException>(() => Create(_manager));

         Assert.Empty(_tasks.Tasks);
      }

      [Fact]
      public async Task Create_WhenProjectIsMissingOrNotVisible_IsNotFound()   // AC-3.1.5
      {
         await Assert.ThrowsAsync<NotFoundException>(() => Create(Outsider));
         await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.CreateAsync(_manager, new CreateTaskCommand(Guid.NewGuid(), "Write tests", null, null, null, null)));
      }

      [Fact]
      public async Task Create_AsEmployeeMember_IsForbidden()   // §4
         => await Assert.ThrowsAsync<ForbiddenException>(() => Create(Ana));

      [Fact]
      public async Task Assign_ToInactiveNonMemberOrUnknownUser_IsRejected()   // AC-3.2.2, AC-3.2.3, BR-T4
      {
         await Assert.ThrowsAsync<BusinessRuleException>(() => Create(_manager, _bob.Id));
         _ana.DeactivateUser();
         await Assert.ThrowsAsync<BusinessRuleException>(() => Create(_manager, _ana.Id));
         var unknown = await Assert.ThrowsAsync<FieldValidationException>(() => Create(_manager, Guid.NewGuid()));

         Assert.Equal("AssignedToUserId", Assert.Single(unknown.Errors).Key);
         Assert.Empty(_tasks.Tasks);
      }

      [Fact]
      public async Task Update_SavesChangesAndKeepsStatus()   // AC-3.3.1, BR-T10
      {
         var task = AddTask(_ana);
         task.ChangeStatus(_project, TaskItemStatus.InReview, CreatedAt);

         var updated = await _service.UpdateAsync(
            _manager,
            task.Id,
            new UpdateTaskCommand("New title", "New", _ana.Id, TaskPriority.Critical, Today.AddDays(-5), task.UpdatedAt));

         Assert.Equal("New title", updated.Title);
         Assert.Equal("New", updated.Description);
         Assert.Equal(TaskPriority.Critical, updated.Priority);
         Assert.Equal(Today.AddDays(-5), updated.DueDate);   // BR-T5: allowed on existing tasks
         Assert.Equal(TaskItemStatus.InReview, updated.Status);
         Assert.Equal(Now, updated.UpdatedAt);
         Assert.Equal(1, _tasks.SaveCount);
      }

      [Fact]
      public async Task Update_WithoutAssignee_UnassignsTheTask()   // AC-3.2.4
      {
         var task = AddTask(_ana);

         await _service.UpdateAsync(_manager, task.Id, ValidUpdate(task));

         Assert.Null(task.AssignedToUserId);
      }

      [Fact]
      public async Task Update_WhenTheTaskChangedSinceItWasLoaded_IsAConflict()   // AC-3.3.3
      {
         var task = AddTask(_ana);
         var loaded = ValidUpdate(task);
         task.ChangeStatus(_project, TaskItemStatus.InProgress, CreatedAt.AddMinutes(5));

         await Assert.ThrowsAsync<ConflictException>(() => _service.UpdateAsync(_manager, task.Id, loaded));

         Assert.Equal("Write tests", task.Title);
         Assert.Equal(0, _tasks.SaveCount);
      }

      [Fact]
      public async Task Update_WithMissingFields_ReturnsAnErrorPerField()
      {
         var task = AddTask();

         var exception = await Assert.ThrowsAsync<FieldValidationException>(() =>
            _service.UpdateAsync(_manager, task.Id, new UpdateTaskCommand(null, null, null, null, null, null)));

         Assert.Equal(["Priority", "Title", "UpdatedAt"], exception.Errors.Keys.Order());
      }

      [Fact]
      public async Task ManagingATask_IsForbiddenForItsEmployeeAndNotFoundForOutsiders()   // AC-3.3.2, §4
      {
         var task = AddTask(_ana);

         await Assert.ThrowsAsync<ForbiddenException>(() => _service.UpdateAsync(Ana, task.Id, ValidUpdate(task)));
         await Assert.ThrowsAsync<ForbiddenException>(() => _service.ArchiveAsync(Ana, task.Id));
         await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(Outsider, task.Id, ValidUpdate(task)));
         await Assert.ThrowsAsync<NotFoundException>(() => _service.ArchiveAsync(Outsider, task.Id));
         await Assert.ThrowsAsync<NotFoundException>(() => _service.ChangeStatusAsync(Outsider, task.Id, Done));
         await Assert.ThrowsAsync<NotFoundException>(() => _service.ArchiveAsync(Admin, Guid.NewGuid()));
         Assert.Equal(0, _tasks.SaveCount);
      }

      [Fact]
      public async Task ChangeStatus_ByAssignedEmployee_SetsAndClearsCompletedAt()   // AC-3.4.1, AC-3.4.3, AC-3.4.4
      {
         var task = AddTask(_ana);

         await _service.ChangeStatusAsync(Ana, task.Id, Done);
         Assert.Equal(Now, task.CompletedAt);

         await _service.ChangeStatusAsync(Ana, task.Id, new ChangeTaskStatusCommand(TaskItemStatus.InProgress));
         Assert.Null(task.CompletedAt);
      }

      [Fact]
      public async Task ChangeStatus_OfSomeoneElsesTask_IsForbiddenForEmployeesOnly()   // AC-3.4.2
      {
         var task = AddTask();

         await Assert.ThrowsAsync<ForbiddenException>(() => _service.ChangeStatusAsync(Ana, task.Id, Done));
         await _service.ChangeStatusAsync(_manager, task.Id, Done);

         Assert.Equal(TaskItemStatus.Done, task.Status);
      }

      [Fact]
      public async Task ChangeStatus_ToTheSameStatus_ChangesNothing()   // AC-3.4.5, BR-T8
      {
         var task = AddTask(_ana);

         await _service.ChangeStatusAsync(Ana, task.Id, new ChangeTaskStatusCommand(TaskItemStatus.ToDo));

         Assert.Equal(CreatedAt, task.UpdatedAt);
      }

      [Theory]
      [InlineData(null)]
      [InlineData((TaskItemStatus)99)]
      public async Task ChangeStatus_WithMissingOrUnknownStatus_FailsOnStatus(TaskItemStatus? status)
      {
         var task = AddTask(_ana);

         var exception = await Assert.ThrowsAsync<FieldValidationException>(() =>
            _service.ChangeStatusAsync(Ana, task.Id, new ChangeTaskStatusCommand(status)));

         Assert.Equal("Status", Assert.Single(exception.Errors).Key);
      }

      [Fact]
      public async Task Archive_KeepsTheTaskButBlocksChanges()   // AC-3.5.1, AC-3.5.2, BR-T11
      {
         var task = AddTask(_ana);

         await _service.ArchiveAsync(_manager, task.Id);

         Assert.True(Assert.Single(_tasks.Tasks).IsArchived);
         await Assert.ThrowsAsync<BusinessRuleException>(() => _service.UpdateAsync(_manager, task.Id, ValidUpdate(task)));
         await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ChangeStatusAsync(Ana, task.Id, Done));
      }

      [Fact]
      public async Task EveryChange_WhenProjectIsArchived_IsRejected()   // BR-T9, AC-2.3.3
      {
         var task = AddTask(_ana);
         ArchiveProject();

         await Assert.ThrowsAsync<BusinessRuleException>(() => _service.UpdateAsync(_manager, task.Id, ValidUpdate(task)));
         await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ChangeStatusAsync(Ana, task.Id, Done));
         await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ArchiveAsync(_manager, task.Id));
         Assert.Equal(0, _tasks.SaveCount);
      }

      private static ChangeTaskStatusCommand Done => new(TaskItemStatus.Done);

      private static User NewUser(string firstName)
         => new(firstName, "Popescu", $"{firstName}@example.com", UserRole.Employee, CreatedAt);

      private static UpdateTaskCommand ValidUpdate(TaskItem task)
         => new("New title", null, null, TaskPriority.Medium, null, task.UpdatedAt);

      private Task<TaskDto> Create(Actor actor, Guid? assigneeId = null)
         => _service.CreateAsync(actor, new CreateTaskCommand(_project.Id, "Write tests", null, assigneeId, null, null));

      private TaskItem AddTask(User? assignee = null)
      {
         var task = new TaskItem(_project, "Write tests", null, _manager.UserId, null, CreatedAt);
         if (assignee is not null)
         {
            task.AssignToUser(_project, assignee, CreatedAt);
         }

         _tasks.Add(task);
         return task;
      }

      private void ArchiveProject()
      {
         _project.ChangeStatus(ProjectStatus.Completed, CreatedAt);
         _project.Archive(CreatedAt);
      }
   }
}
