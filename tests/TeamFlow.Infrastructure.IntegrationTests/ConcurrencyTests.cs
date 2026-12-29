using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Exceptions;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Infrastructure.IntegrationTests
{
   public class ConcurrencyTests : DatabaseTest
   {
      public ConcurrencyTests(DatabaseFixture database) : base(database)
      {
      }

      [Fact]
      public async Task Save_WhenTheTaskWasChangedMeanwhile_IsAConflict()   // AC-3.3.3
      {
         var paul = NewUser("Paul");
         var project = NewProject(paul);
         var task = NewTask(project);
         await Save(paul, project, task);
         var first = NewScope<ITaskRepository>();
         var second = NewScope<ITaskRepository>();
         (await first.GetByIdAsync(task.Id))!.ChangeStatus(project, TaskItemStatus.Done, Now.AddMinutes(1));
         (await second.GetByIdAsync(task.Id))!.ChangeStatus(project, TaskItemStatus.InReview, Now.AddMinutes(2));
         await first.SaveChangesAsync();

         await Assert.ThrowsAsync<ConflictException>(() => second.SaveChangesAsync());

         Assert.Equal(TaskItemStatus.Done, (await NewScope<ITaskRepository>().GetByIdAsync(task.Id))!.Status);
      }

      [Fact]
      public async Task GetForUpdate_WaitsForTheOtherChange_AndThenSeesIt()   // BR-T4 and BR-P12 at the same moment
      {
         var paul = NewUser("Paul");
         var ana = NewUser("Ana");
         var project = NewProject(paul);
         project.AddMember(ana, Now);
         await Save(paul, ana, project);
         var removing = NewScope<IProjectRepository>();
         var assigning = NewScope<IProjectRepository>();

         var locked = await removing.GetForUpdateAsync(project.Id);
         var waiting = assigning.GetForUpdateAsync(project.Id);
         await Task.Delay(300);
         Assert.False(waiting.IsCompleted);

         locked!.RemoveMember(ana.Id, openTaskCount: 0, Now);
         await removing.SaveChangesAsync();

         var seen = await waiting.WaitAsync(TimeSpan.FromSeconds(10));
         Assert.False(seen!.IsMember(ana.Id));
      }

      [Fact]
      public async Task GetForUpdate_DoesNotBlockOtherProjectsOrReaders()
      {
         var paul = NewUser("Paul");
         var website = NewProject(paul);
         var mobile = NewProject(paul, "Mobile");
         await Save(paul, website, mobile);
         await NewScope<IProjectRepository>().GetForUpdateAsync(website.Id);

         var timeout = TimeSpan.FromSeconds(5);
         Assert.NotNull(await NewScope<IProjectRepository>().GetForUpdateAsync(mobile.Id).WaitAsync(timeout));
         Assert.NotNull(await NewScope<IProjectReader>().GetDetailsAsync(website.Id, null).WaitAsync(timeout));
      }
   }
}
