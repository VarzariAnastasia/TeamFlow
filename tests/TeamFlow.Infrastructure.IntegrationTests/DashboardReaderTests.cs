using TeamFlow.Application.Abstractions;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Infrastructure.IntegrationTests
{
   public class DashboardReaderTests : DatabaseTest
   {
      public DashboardReaderTests(DatabaseFixture database) : base(database)
      {
      }

      [Fact]
      public async Task GetCounts_CountsOnlyWhatTheUserCanSee()   // AC-5.1.1, AC-5.1.3, AC-5.1.6, BR-T11
      {
         var paul = NewUser("Paul");
         var ana = NewUser("Ana");
         var website = NewProject(paul, "Website", ProjectStatus.Active);
         var empty = NewProject(paul, "Empty", ProjectStatus.OnHold);
         var hidden = NewProject(paul, "Hidden", ProjectStatus.Active);
         var archived = NewProject(paul, "Archived", ProjectStatus.Completed);
         website.AddMember(ana, Now);
         empty.AddMember(ana, Now);
         archived.AddMember(ana, Now);
         archived.Archive(Now);
         await Save(paul, ana, website, empty, hidden, archived);
         await Save(
            NewTask(website, TaskItemStatus.ToDo, ana),
            NewTask(website, TaskItemStatus.ToDo, ana),
            NewTask(website, TaskItemStatus.Done, ana),
            NewTask(website, TaskItemStatus.Done, ana, archived: true),
            NewTask(website, TaskItemStatus.InReview, paul),
            NewTask(hidden, TaskItemStatus.Done, paul));

         var forAna = await NewScope<IDashboardReader>().GetCountsAsync(ana.Id, visibleToUserId: ana.Id);
         var forEveryProject = await NewScope<IDashboardReader>().GetCountsAsync(paul.Id, visibleToUserId: null);

         Assert.Equal(1, forAna.ActiveProjectCount);
         Assert.Equal(
            new Dictionary<TaskItemStatus, int> { [TaskItemStatus.ToDo] = 2, [TaskItemStatus.Done] = 1 },
            forAna.AssignedTaskCounts);
         Assert.Equal(
            [
               new ProjectProgress(empty.Id, "Empty", ProjectStatus.OnHold, 0, 0),
               new ProjectProgress(website.Id, "Website", ProjectStatus.Active, 4, 1)
            ],
            forAna.Projects);

         Assert.Equal(2, forEveryProject.ActiveProjectCount);
         Assert.Equal(["Empty", "Hidden", "Website"], forEveryProject.Projects.Select(project => project.Name));
         Assert.Equal(
            new Dictionary<TaskItemStatus, int> { [TaskItemStatus.InReview] = 1, [TaskItemStatus.Done] = 1 },
            forEveryProject.AssignedTaskCounts);
      }
   }
}
