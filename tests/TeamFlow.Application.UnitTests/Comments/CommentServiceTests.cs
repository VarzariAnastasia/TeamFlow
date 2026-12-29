using TeamFlow.Application.Authorization;
using TeamFlow.Application.Comments;
using TeamFlow.Application.Exceptions;
using TeamFlow.Application.UnitTests.Fakes;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;
using TeamFlow.Domain.Exceptions;

namespace TeamFlow.Application.UnitTests.Comments
{
   public class CommentServiceTests
   {
      private static readonly DateTime CreatedAt = new(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc);
      private static readonly DateTime Now = new(2026, 11, 23, 10, 0, 0, DateTimeKind.Utc);
      private static readonly SaveCommentCommand Valid = new(" Looks good ");

      private readonly InMemoryCommentRepository _comments = new();
      private readonly InMemoryTaskRepository _tasks = new();
      private readonly InMemoryProjectRepository _projects = new();
      private readonly InMemoryUserRepository _users = new();
      private readonly CommentService _service;

      private readonly User _admin = NewUser("Adam", UserRole.Administrator);
      private readonly User _manager = NewUser("Paula", UserRole.ProjectManager);
      private readonly User _ana = NewUser("Ana", UserRole.Employee);
      private readonly User _outsider = NewUser("Olga", UserRole.ProjectManager);
      private readonly Project _project;
      private readonly TaskItem _task;

      public CommentServiceTests()
      {
         _service = new CommentService(_comments, _tasks, _projects, _users, new FixedClock(Now));
         foreach (var user in new[] { _admin, _manager, _ana, _outsider })
         {
            _users.AddAsync(user);
         }

         _project = new Project("Website", null, CreatedAt, null, _manager.Id, CreatedAt);
         _project.AddMember(_ana, CreatedAt);
         _projects.AddAsync(_project);
         _task = new TaskItem(_project, "Write tests", null, _manager.Id, null, CreatedAt);
         _tasks.Add(_task);
      }

      [Fact]
      public async Task Add_AsMember_SavesTheCommentWithMeAsAuthor()   // AC-4.1.1
      {
         var result = await _service.AddAsync(As(_ana), _task.Id, Valid);

         var comment = Assert.Single(_comments.Comments);
         Assert.Equal(comment.Id, result.Id);
         Assert.Equal(_task.Id, comment.TaskId);
         Assert.Equal(_ana.Id, comment.UserId);
         Assert.Equal("Looks good", comment.Content);
         Assert.Equal(Now, comment.CreatedAt);
         Assert.Equal("Ana Popescu", result.AuthorName);
         Assert.True(result.CanEdit && result.CanDelete);
         Assert.Equal(1, _comments.SaveCount);
      }

      [Fact]
      public async Task Add_DoesNotChangeTheTask()   // otherwise a comment would make open edits of the task fail (AC-3.3.3)
      {
         await _service.AddAsync(As(_ana), _task.Id, Valid);

         Assert.Equal(CreatedAt, _task.UpdatedAt);
      }

      [Fact]
      public async Task Add_AsAdministrator_WorksInEveryProject()   // §4
         => Assert.Equal(_admin.Id, (await _service.AddAsync(As(_admin), _task.Id, Valid)).UserId);

      [Theory]
      [InlineData(null)]
      [InlineData("   ")]
      public async Task AddAndUpdate_WithoutContent_FailOnContent(string? content)   // AC-4.1.2, BR-C1
         => await AssertInvalidContent(content);

      [Fact]
      public async Task AddAndUpdate_WithTooLongContent_FailOnContent()   // AC-4.1.2, BR-C1
         => await AssertInvalidContent(new string('a', 2001));

      [Fact]
      public async Task AnyChange_ByNonMember_IsNotFound()   // §4
      {
         var comment = AddComment(_ana);

         await Assert.ThrowsAsync<NotFoundException>(() => _service.AddAsync(As(_outsider), _task.Id, Valid));
         var hidden = await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(As(_outsider), comment.Id, Valid));
         await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(As(_outsider), comment.Id));

         Assert.Equal($"Comment '{comment.Id}' was not found.", hidden.Message);
         Assert.Equal(0, _comments.SaveCount);
      }

      [Fact]
      public async Task AnyChange_WhenMissing_IsNotFound()
      {
         var id = Guid.NewGuid();

         await Assert.ThrowsAsync<NotFoundException>(() => _service.AddAsync(As(_admin), id, Valid));
         var missing = await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(As(_admin), id, Valid));
         await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(As(_admin), id));

         Assert.Equal($"Comment '{id}' was not found.", missing.Message);
      }

      [Fact]
      public async Task Update_OwnComment_SetsContentAndUpdatedAt()   // AC-4.3.1, BR-C2
      {
         var comment = AddComment(_ana);

         await _service.UpdateAsync(As(_ana), comment.Id, new SaveCommentCommand(" Updated "));

         Assert.Equal("Updated", comment.Content);
         Assert.Equal(Now, comment.UpdatedAt);
         Assert.Equal(1, _comments.SaveCount);
      }

      [Fact]
      public async Task Update_SomeoneElsesComment_IsForbiddenEvenForManagersAndAdministrators()   // AC-4.3.2, BR-C2
      {
         var comment = AddComment(_ana);

         await Assert.ThrowsAsync<ForbiddenException>(() => _service.UpdateAsync(As(_manager), comment.Id, Valid));
         await Assert.ThrowsAsync<ForbiddenException>(() => _service.UpdateAsync(As(_admin), comment.Id, Valid));

         Assert.Equal("Original", comment.Content);
      }

      [Fact]
      public async Task Delete_ByAuthorOrAdministrator_RemovesIt()   // AC-4.3.3, BR-C3
      {
         var first = AddComment(_ana);
         var second = AddComment(_ana);

         await _service.DeleteAsync(As(_ana), first.Id);
         await _service.DeleteAsync(As(_admin), second.Id);

         Assert.Empty(_comments.Comments);
         Assert.Equal(2, _comments.SaveCount);
      }

      [Fact]
      public async Task Delete_SomeoneElsesComment_IsForbiddenForManagers()   // BR-C3, §4
      {
         var comment = AddComment(_ana);

         await Assert.ThrowsAsync<ForbiddenException>(() => _service.DeleteAsync(As(_manager), comment.Id));

         Assert.Single(_comments.Comments);
      }

      [Theory]
      [InlineData(true)]
      [InlineData(false)]
      public async Task AnyChange_WhenTaskOrProjectIsArchived_IsRejected(bool archiveTask)   // AC-4.1.3, BR-C4
      {
         var comment = AddComment(_ana);
         if (archiveTask)
         {
            _task.ArchiveTask(_project, CreatedAt);
         }
         else
         {
            _project.ChangeStatus(ProjectStatus.Completed, CreatedAt);
            _project.Archive(CreatedAt);
         }

         await Assert.ThrowsAsync<BusinessRuleException>(() => _service.AddAsync(As(_ana), _task.Id, Valid));
         await Assert.ThrowsAsync<BusinessRuleException>(() => _service.UpdateAsync(As(_ana), comment.Id, Valid));
         await Assert.ThrowsAsync<BusinessRuleException>(() => _service.DeleteAsync(As(_admin), comment.Id));

         Assert.Equal("Original", Assert.Single(_comments.Comments).Content);
         Assert.Equal(0, _comments.SaveCount);
      }

      private async Task AssertInvalidContent(string? content)
      {
         var comment = AddComment(_ana);
         var command = new SaveCommentCommand(content);

         var add = await Assert.ThrowsAsync<FieldValidationException>(() => _service.AddAsync(As(_ana), _task.Id, command));
         var update = await Assert.ThrowsAsync<FieldValidationException>(() => _service.UpdateAsync(As(_ana), comment.Id, command));

         Assert.Equal("Content", Assert.Single(add.Errors).Key);
         Assert.Equal("Content", Assert.Single(update.Errors).Key);
         Assert.Equal(0, _comments.SaveCount);
      }

      private static Actor As(User user) => new(user.Id, user.Role);

      private static User NewUser(string firstName, UserRole role)
         => new(firstName, "Popescu", $"{firstName}@example.com", role, CreatedAt);

      private TaskComment AddComment(User author)
      {
         var comment = new TaskComment(_project, _task, author.Id, "Original", CreatedAt);
         _comments.AddAsync(comment);
         return comment;
      }
   }
}
