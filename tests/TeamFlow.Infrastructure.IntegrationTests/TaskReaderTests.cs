using TeamFlow.Application.Abstractions;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Infrastructure.IntegrationTests
{
   public class TaskReaderTests : DatabaseTest
   {
      private static readonly DateOnly Today = DateOnly.FromDateTime(Now);

      private static readonly TaskSearchCriteria Everything = new(
         null, Enum.GetValues<TaskItemStatus>(), null, null, null, null, null, Today, null, TaskSortField.DueDate, false, null, 1, 20);

      private readonly User _paul = NewUser("Paul");
      private readonly User _ana = NewUser("Ana");
      private readonly Project _website;
      private readonly Project _mobile;

      public TaskReaderTests(DatabaseFixture database) : base(database)
      {
         _website = NewProject(_paul);
         _website.AddMember(_ana, Now);
         _mobile = NewProject(_paul, "Mobile");
      }

      [Fact]
      public async Task Search_CombinesFilters()   // AC-3.6.1
      {
         await SaveTasks(
            Task("A", due: -2, priority: TaskPriority.High, assignee: _ana),
            Task("B", due: 0, status: TaskItemStatus.InProgress),
            Task("C", due: -2, status: TaskItemStatus.Done),
            Task("D 100%"),
            Task("E", due: 5, project: _mobile));

         Assert.Equal("A,B,C,D 100%", await Titles(Everything with { ProjectId = _website.Id, SortBy = TaskSortField.Title }));
         Assert.Equal("B", await Titles(Everything with { Statuses = [TaskItemStatus.InProgress] }));
         Assert.Equal("A", await Titles(Everything with { Priority = TaskPriority.High }));
         Assert.Equal("A", await Titles(Everything with { AssignedToUserId = _ana.Id }));
         Assert.Equal("A,C", await Titles(Everything with { DueBefore = Today, SortBy = TaskSortField.Title }));
         Assert.Equal("E", await Titles(Everything with { DueAfter = Today }));
         Assert.Equal("D 100%", await Titles(Everything with { Search = "d 100%" }));
         Assert.Equal("A", await Titles(Everything with { IsOverdue = true }));
         Assert.Equal("B,C,D 100%,E", await Titles(Everything with { IsOverdue = false, SortBy = TaskSortField.Title }));
         Assert.Equal("", await Titles(Everything with { ProjectId = _mobile.Id, Priority = TaskPriority.High }));
      }

      [Fact]
      public async Task Search_ReturnsOnlyVisibleAndNeverArchivedTasks()   // AC-3.6.3, AC-3.5.1
      {
         var archived = Task("Archived");
         archived.ArchiveTask(_website, Now);
         await SaveTasks(Task("Website"), Task("Mobile", project: _mobile), archived);

         Assert.Equal("Mobile,Website", await Titles(Everything with { SortBy = TaskSortField.Title }));
         Assert.Equal("Website", await Titles(Everything with { VisibleToUserId = _ana.Id }));
      }

      [Fact]
      public async Task Search_SortsByEveryFieldInBothDirections()   // AC-3.6.2
      {
         await SaveTasks(
            Task("B", due: 1, priority: TaskPriority.Critical, status: TaskItemStatus.InReview, created: 2, updated: 3),
            Task("C", due: null, priority: TaskPriority.Low, status: TaskItemStatus.Done, created: 1, updated: 5),
            Task("A", due: 2, priority: TaskPriority.High, status: TaskItemStatus.ToDo, created: 0, updated: 4));

         await AssertOrder(TaskSortField.DueDate, "B,A,C", "A,B,C");   // no due date: last in both directions
         await AssertOrder(TaskSortField.Priority, "C,A,B", "B,A,C");
         await AssertOrder(TaskSortField.Status, "A,B,C", "C,B,A");
         await AssertOrder(TaskSortField.CreatedAt, "A,C,B", "B,C,A");
         await AssertOrder(TaskSortField.UpdatedAt, "B,A,C", "C,A,B");
         await AssertOrder(TaskSortField.Title, "A,B,C", "C,B,A");
      }

      [Fact]
      public async Task Search_PagesTasksWithEqualSortValuesWithoutRepeats()   // AC-3.6.4, AC-PG-4
      {
         await SaveTasks(Enumerable.Range(0, 45).Select(i => Task($"Task {i}")).ToArray());
         var reader = NewScope<ITaskReader>();

         var pages = new List<TaskSearchPage>();
         for (var page = 1; page <= 4; page++)
         {
            pages.Add(await reader.SearchAsync(Everything with { Page = page }));
         }

         Assert.Equal([20, 20, 5, 0], pages.Select(page => page.Items.Count));
         Assert.All(pages, page => Assert.Equal(45, page.TotalCount));
         Assert.Equal(45, pages.SelectMany(page => page.Items).Select(task => task.Id).Distinct().Count());
      }

      [Fact]
      public async Task Search_ReturnsProjectAndAssigneeNames()   // AC-3.6.5
      {
         var task = Task("A", due: 1, priority: TaskPriority.High, assignee: _ana);
         await SaveTasks(task, Task("B", due: 2));

         var page = await NewScope<ITaskReader>().SearchAsync(Everything);

         Assert.Equal(
            new TaskSummary(
               task.Id, "A", _website.Id, "Website", _ana.Id, "Ana Popescu", TaskItemStatus.ToDo, TaskPriority.High, Today.AddDays(1), Now),
            page.Items[0]);
         Assert.Null(page.Items[1].AssigneeName);
      }

      [Fact]
      public async Task GetDetails_ReturnsNamesAndCommentsOldestFirst()   // AC-3.8.1, BR-C5
      {
         var task = Task("A", assignee: _ana, status: TaskItemStatus.Done);
         await SaveTasks(task);
         await Save(
            new TaskComment(_website, task, _paul.Id, "Second", Now.AddMinutes(2)),
            new TaskComment(_website, task, _ana.Id, "First", Now.AddMinutes(1)));

         var details = await NewScope<ITaskReader>().GetDetailsAsync(task.Id, visibleToUserId: _ana.Id);

         Assert.NotNull(details);
         Assert.Equal("Website", details.ProjectName);
         Assert.Equal("Ana Popescu", details.AssigneeName);
         Assert.Equal("Paul Popescu", details.CreatedByName);
         Assert.Equal(task.CompletedAt, details.CompletedAt);
         Assert.Equal(DateTimeKind.Utc, details.UpdatedAt.Kind);
         Assert.Equal(["First", "Second"], details.Comments.Select(comment => comment.Content));
         Assert.Equal("Ana Popescu", details.Comments[0].AuthorName);
      }

      [Fact]
      public async Task GetDetails_WhenNotVisibleOrMissing_ReturnsNull()   // AC-3.8.2
      {
         var task = Task("A", project: _mobile);
         await SaveTasks(task);
         var reader = NewScope<ITaskReader>();

         Assert.Null(await reader.GetDetailsAsync(task.Id, visibleToUserId: _ana.Id));
         Assert.Null(await reader.GetDetailsAsync(Guid.NewGuid(), visibleToUserId: null));
         Assert.NotNull(await reader.GetDetailsAsync(task.Id, visibleToUserId: null));
      }

      [Fact]
      public async Task GetDetails_SaysWhetherTheProjectIsArchived()   // BR-C4
      {
         var task = Task("A");
         _mobile.ChangeStatus(ProjectStatus.Completed, Now);
         var inArchived = Task("B", project: _mobile);
         _mobile.Archive(Now);
         await SaveTasks(task, inArchived);
         var reader = NewScope<ITaskReader>();

         Assert.False((await reader.GetDetailsAsync(task.Id, null))!.IsProjectArchived);
         Assert.True((await reader.GetDetailsAsync(inArchived.Id, null))!.IsProjectArchived);
      }

      private TaskItem Task(
         string title,
         int? due = null,
         TaskPriority priority = TaskPriority.Medium,
         TaskItemStatus status = TaskItemStatus.ToDo,
         User? assignee = null,
         Project? project = null,
         int created = 0,
         int updated = 0)
      {
         project ??= _website;
         DateOnly? dueDate = due is int days ? Today.AddDays(days) : null;
         var task = new TaskItem(project, title, null, _paul.Id, null, Now.AddHours(created));
         task.Update(project, title, null, assignee, status, priority, dueDate, Now.AddHours(updated));
         return task;
      }

      private async Task SaveTasks(params TaskItem[] tasks)
      {
         await Save(_paul, _ana, _website, _mobile);
         await Save(tasks.Cast<object>().ToArray());
      }

      private async Task<string> Titles(TaskSearchCriteria criteria)
         => string.Join(",", (await NewScope<ITaskReader>().SearchAsync(criteria)).Items.Select(task => task.Title));

      private async Task AssertOrder(TaskSortField field, string ascending, string descending)
      {
         Assert.Equal(ascending, await Titles(Everything with { SortBy = field }));
         Assert.Equal(descending, await Titles(Everything with { SortBy = field, Descending = true }));
      }
   }
}
