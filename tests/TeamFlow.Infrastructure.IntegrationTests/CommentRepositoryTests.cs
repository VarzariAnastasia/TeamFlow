using TeamFlow.Application.Abstractions;
using TeamFlow.Domain.Entities;

namespace TeamFlow.Infrastructure.IntegrationTests
{
   public class CommentRepositoryTests : DatabaseTest
   {
      public CommentRepositoryTests(DatabaseFixture database) : base(database)
      {
      }

      [Fact]
      public async Task Comment_IsAddedEditedAndPermanentlyDeleted()   // US-4.1, US-4.3, BR-C3
      {
         var paul = NewUser("Paul");
         var project = NewProject(paul);
         var task = NewTask(project);
         await Save(paul, project, task);
         var content = new string('ș', TaskComment.ContentMaxLength);
         var comment = new TaskComment(project, task, paul.Id, content, Now);

         var adding = NewScope<ICommentRepository>();
         await adding.AddAsync(comment);
         await adding.SaveChangesAsync();

         var editing = NewScope<ICommentRepository>();
         Assert.Equal(task.Id, await editing.GetTaskIdAsync(comment.Id));
         var loaded = await editing.GetByIdAsync(comment.Id);
         Assert.Equal(content, loaded!.Content);
         Assert.Null(loaded.UpdatedAt);
         loaded.UpdateContent(project, task, "Updated", Now.AddHours(1));
         await editing.SaveChangesAsync();

         var deleting = NewScope<ICommentRepository>();
         var edited = await deleting.GetByIdAsync(comment.Id);
         Assert.Equal("Updated", edited!.Content);
         Assert.Equal(Now.AddHours(1), edited.UpdatedAt);
         deleting.Remove(edited);
         await deleting.SaveChangesAsync();

         Assert.Null(await NewScope<ICommentRepository>().GetByIdAsync(comment.Id));
         Assert.Null(await NewScope<ICommentRepository>().GetTaskIdAsync(comment.Id));
      }
   }
}
