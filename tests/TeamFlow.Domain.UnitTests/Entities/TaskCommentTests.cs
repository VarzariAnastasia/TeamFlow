using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;
using TeamFlow.Domain.Exceptions;

namespace TeamFlow.Domain.UnitTests.Entities
{
   public class TaskCommentTests
   {
      private static readonly DateTime Now = new(2026, 11, 23, 10, 0, 0, DateTimeKind.Utc);

      private static readonly Guid AuthorId = Guid.NewGuid();

      private readonly Project _project = new("Website", null, Now, null, AuthorId, Now);
      private readonly TaskItem _task;

      public TaskCommentTests()
      {
         _task = NewTask();
      }

      private TaskItem NewTask() => new(_project, "Write tests", null, AuthorId, null, Now);

      private TaskComment CreateComment(string content = "Looks good")
          => new(_project, _task, AuthorId, content, Now);

      [Fact]
      public void Constructor_WithValidData_SetsFields()
      {
         var comment = CreateComment();

         Assert.NotEqual(Guid.Empty, comment.Id);
         Assert.Equal(_task.Id, comment.TaskId);
         Assert.Equal(AuthorId, comment.UserId);
         Assert.Equal("Looks good", comment.Content);
         Assert.Equal(Now, comment.CreatedAt);
         Assert.Null(comment.UpdatedAt);
      }

      [Theory]
      [InlineData("")]
      [InlineData("   ")]
      [InlineData(null)]
      public void Constructor_WithEmptyContent_Throws(string? content)   // BR-C1
      {
         Assert.Throws<BusinessRuleException>(() => CreateComment(content!));
      }

      [Fact]
      public void Constructor_WithContentOf2000Chars_Succeeds()   // BR-C1 boundary
      {
         var content = new string('a', 2000);

         var comment = CreateComment(content);

         Assert.Equal(content, comment.Content);
      }

      [Fact]
      public void Constructor_WithContentOf2001Chars_Throws()   // BR-C1
      {
         Assert.Throws<BusinessRuleException>(() => CreateComment(new string('a', 2001)));
      }

      [Fact]
      public void Constructor_TrimsContent()   // BR-C1
      {
         var comment = CreateComment("  Looks good  ");

         Assert.Equal("Looks good", comment.Content);
      }

      [Fact]
      public void UpdateContent_SetsContentAndUpdatedAt()   // BR-C2
      {
         var comment = CreateComment();
         var later = Now.AddHours(1);

         comment.UpdateContent(_project, _task, "  Updated text  ", later);

         Assert.Equal("Updated text", comment.Content);
         Assert.Equal(later, comment.UpdatedAt);
         Assert.Equal(Now, comment.CreatedAt);
      }

      [Fact]
      public void UpdateContent_WithEmptyContent_ThrowsAndKeepsOriginal()   // BR-C1
      {
         var comment = CreateComment();

         Assert.Throws<BusinessRuleException>(() => comment.UpdateContent(_project, _task, "   ", Now.AddHours(1)));
         Assert.Equal("Looks good", comment.Content);
         Assert.Null(comment.UpdatedAt);
      }

      [Fact]
      public void EveryChange_WhenTaskIsArchived_Throws()   // BR-C4, AC-3.5.2
      {
         var comment = CreateComment();
         _task.ArchiveTask(_project, Now);

         AssertNothingIsAllowed(comment);
      }

      [Fact]
      public void EveryChange_WhenProjectIsArchived_Throws()   // BR-C4, BR-T9
      {
         var comment = CreateComment();
         _project.ChangeStatus(ProjectStatus.Completed, Now);
         _project.Archive(Now);

         AssertNothingIsAllowed(comment);
      }

      [Fact]
      public void Change_WithAnotherTask_Throws()
      {
         var comment = CreateComment();

         Assert.Throws<ArgumentException>(() => comment.UpdateContent(_project, NewTask(), "Updated", Now));
         Assert.Throws<ArgumentException>(() => comment.EnsureCanBeDeleted(_project, NewTask()));
      }

      private void AssertNothingIsAllowed(TaskComment comment)
      {
         Assert.Throws<BusinessRuleException>(() => CreateComment());
         Assert.Throws<BusinessRuleException>(() => comment.UpdateContent(_project, _task, "Updated", Now));
         Assert.Throws<BusinessRuleException>(() => comment.EnsureCanBeDeleted(_project, _task));
         Assert.Equal("Looks good", comment.Content);
      }
   }
}
