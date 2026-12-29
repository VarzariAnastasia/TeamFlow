using TeamFlow.Application.Abstractions;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Infrastructure.IntegrationTests
{
   public class ProjectReaderTests : DatabaseTest
   {
      private static readonly ProjectStatus[] AllStatuses = Enum.GetValues<ProjectStatus>();

      public ProjectReaderTests(DatabaseFixture database) : base(database)
      {
      }

      [Fact]
      public async Task Search_ReturnsAllOrOnlyVisibleProjects()   // AC-2.5.1
      {
         var paul = NewUser("Paul");
         var ana = NewUser("Ana");
         var website = NewProject(paul);
         website.AddMember(ana, Now);
         await Save(paul, ana, website, NewProject(paul, "Mobile"));
         var reader = NewScope<IProjectReader>();

         var all = await reader.SearchAsync(new ProjectSearchCriteria(null, AllStatuses, null, 1, 20));
         var visible = await reader.SearchAsync(new ProjectSearchCriteria(null, AllStatuses, ana.Id, 1, 20));

         Assert.Equal(["Mobile", "Website"], all.Items.Select(project => project.Name));
         Assert.Equal("Website", Assert.Single(visible.Items).Name);
         Assert.Equal(1, visible.TotalCount);
      }

      [Fact]
      public async Task Search_FiltersByStatusAndName()   // AC-2.5.2
      {
         var paul = NewUser("Paul");
         await Save(
            paul,
            NewProject(paul, "Website A", ProjectStatus.Active),
            NewProject(paul, "Website B", ProjectStatus.OnHold),
            NewProject(paul, "Website C", ProjectStatus.Archived),
            NewProject(paul, "Mobile", ProjectStatus.Active));

         var page = await NewScope<IProjectReader>().SearchAsync(
            new ProjectSearchCriteria("WEBSITE", [ProjectStatus.Active, ProjectStatus.OnHold], null, 1, 20));

         Assert.Equal(["Website A", "Website B"], page.Items.Select(project => project.Name));
      }

      [Fact]
      public async Task Search_ReturnsMemberAndTaskCounts()   // AC-2.5.3, BR-P14
      {
         var paul = NewUser("Paul");
         var ana = NewUser("Ana");
         var project = NewProject(paul);
         project.AddMember(ana, Now);
         var empty = NewProject(paul, "Empty");
         await Save(paul, ana, project, empty);
         await Save(
            NewTask(project, TaskItemStatus.Done),
            NewTask(project, TaskItemStatus.InProgress),
            NewTask(project),
            NewTask(project, TaskItemStatus.Done, archived: true));

         var page = await NewScope<IProjectReader>().SearchAsync(new ProjectSearchCriteria(null, AllStatuses, null, 1, 20));

         Assert.Equal(
            [
               new ProjectSummary(empty.Id, "Empty", ProjectStatus.Planned, Start, Start.AddDays(30), 1, 0, 0),
               new ProjectSummary(project.Id, "Website", ProjectStatus.Planned, Start, Start.AddDays(30), 2, 3, 1)
            ],
            page.Items);
      }

      [Fact]
      public async Task Search_PagesAfterSorting()   // AC-2.5.4, AC-PG-4, AC-PG-5
      {
         var paul = NewUser("Paul");
         await Save(paul, NewProject(paul, "C"), NewProject(paul, "A"), NewProject(paul, "B"));
         var reader = NewScope<IProjectReader>();

         var second = await reader.SearchAsync(new ProjectSearchCriteria(null, AllStatuses, null, 2, 2));
         var beyond = await reader.SearchAsync(new ProjectSearchCriteria(null, AllStatuses, null, 9, 2));

         Assert.Equal("C", Assert.Single(second.Items).Name);
         Assert.Equal(3, second.TotalCount);
         Assert.Empty(beyond.Items);
         Assert.Equal(3, beyond.TotalCount);
      }

      [Fact]
      public async Task GetDetails_ReturnsCreatorMembersAndTaskCounts()   // AC-2.6.1
      {
         var paul = NewUser("Paul", role: UserRole.ProjectManager);
         var ana = NewUser("Ana");
         var project = NewProject(paul);
         project.AddMember(ana, Now);
         await Save(paul, ana, project);
         await Save(
            NewTask(project, TaskItemStatus.Done),
            NewTask(project, TaskItemStatus.Done),
            NewTask(project),
            NewTask(project, TaskItemStatus.InReview, archived: true));

         var details = await NewScope<IProjectReader>().GetDetailsAsync(project.Id, visibleToUserId: ana.Id);

         Assert.NotNull(details);
         Assert.Equal("Website", details.Name);
         Assert.Equal("Paul Popescu", details.CreatedByName);
         Assert.Equal(
            [
               new ProjectMemberSummary(ana.Id, "Ana Popescu", UserRole.Employee),
               new ProjectMemberSummary(paul.Id, "Paul Popescu", UserRole.ProjectManager)
            ],
            details.Members);
         Assert.Equal(2, details.TaskCounts.Count);
         Assert.Equal(1, details.TaskCounts[TaskItemStatus.ToDo]);
         Assert.Equal(2, details.TaskCounts[TaskItemStatus.Done]);
      }

      [Fact]
      public async Task GetDetails_WhenNotVisibleOrMissing_ReturnsNull()   // AC-2.6.2
      {
         var paul = NewUser("Paul");
         var ana = NewUser("Ana");
         var project = NewProject(paul);
         await Save(paul, ana, project);
         var reader = NewScope<IProjectReader>();

         Assert.Null(await reader.GetDetailsAsync(project.Id, visibleToUserId: ana.Id));
         Assert.Null(await reader.GetDetailsAsync(Guid.NewGuid(), visibleToUserId: null));
         Assert.NotNull(await reader.GetDetailsAsync(project.Id, visibleToUserId: null));
      }
   }
}
