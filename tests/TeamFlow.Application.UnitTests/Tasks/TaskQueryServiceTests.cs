using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Authorization;
using TeamFlow.Application.Exceptions;
using TeamFlow.Application.Tasks;
using TeamFlow.Application.UnitTests.Fakes;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.UnitTests.Tasks
{
   /// <summary>
   /// What the service asks the reader for. The queries themselves are tested against a database in TaskReaderTests.
   /// </summary>
   public class TaskQueryServiceTests
   {
      private static readonly DateTime Now = new(2026, 11, 23, 10, 0, 0, DateTimeKind.Utc);
      private static readonly DateOnly Today = DateOnly.FromDateTime(Now);
      private static readonly Actor Admin = new(Guid.NewGuid(), UserRole.Administrator);
      private static readonly Actor Employee = new(Guid.NewGuid(), UserRole.Employee);

      private readonly StubReader _reader = new();
      private readonly TaskQueryService _service;

      public TaskQueryServiceTests()
      {
         _service = new TaskQueryService(_reader, new FixedClock(Now));
      }

      [Fact]
      public async Task Search_ByDefault_ReturnsAllStatusesSortedByDueDate()   // AC-3.6.2
      {
         await _service.SearchAsync(Employee, new TaskSearchQuery());

         Assert.Equal(Enum.GetValues<TaskItemStatus>(), _reader.Criteria!.Statuses);
         Assert.Equal(TaskSortField.DueDate, _reader.Criteria.SortBy);
         Assert.False(_reader.Criteria.Descending);
         Assert.Equal(Today, _reader.Criteria.Today);
      }

      [Fact]
      public async Task Search_LimitsEveryoneButAdministratorsToTheirProjects()   // AC-3.6.3
      {
         await _service.SearchAsync(Employee, new TaskSearchQuery());
         Assert.Equal(Employee.UserId, _reader.Criteria!.VisibleToUserId);

         await _service.SearchAsync(Admin, new TaskSearchQuery());
         Assert.Null(_reader.Criteria.VisibleToUserId);
      }

      [Theory]
      [InlineData("dueDate", TaskSortField.DueDate)]
      [InlineData("priority", TaskSortField.Priority)]
      [InlineData("status", TaskSortField.Status)]
      [InlineData("createdAt", TaskSortField.CreatedAt)]
      [InlineData("updatedAt", TaskSortField.UpdatedAt)]
      [InlineData("title", TaskSortField.Title)]
      public async Task Search_AcceptsEveryDocumentedSortField(string sortBy, TaskSortField expected)   // AC-3.6.2
      {
         await _service.SearchAsync(Admin, new TaskSearchQuery(SortBy: sortBy, SortDirection: "desc"));

         Assert.Equal(expected, _reader.Criteria!.SortBy);
         Assert.True(_reader.Criteria.Descending);
      }

      [Fact]
      public async Task Search_WithInvalidValues_ReturnsAnErrorPerField()   // AC-3.6.2, AC-PG-1, AC-PG-2
      {
         var exception = await Assert.ThrowsAsync<FieldValidationException>(() => _service.SearchAsync(Admin, new TaskSearchQuery(
            Status: (TaskItemStatus)99, Priority: (TaskPriority)99, SortBy: "1", SortDirection: "up", Page: 0, PageSize: 101)));

         Assert.Equal(["Page", "PageSize", "Priority", "SortBy", "SortDirection", "Status"], exception.Errors.Keys.Order());
      }

      [Fact]
      public async Task SearchMine_ReturnsOnlyMyOpenTasks()   // AC-3.7.1
      {
         await _service.SearchMineAsync(Employee, new TaskSearchQuery(AssignedToUserId: Guid.NewGuid()));

         Assert.Equal(Employee.UserId, _reader.Criteria!.AssignedToUserId);
         Assert.Equal([TaskItemStatus.ToDo, TaskItemStatus.InProgress, TaskItemStatus.InReview], _reader.Criteria.Statuses);
      }

      [Fact]
      public async Task SearchMine_WithStatusDone_ReturnsDoneTasks()   // AC-3.7.2
      {
         await _service.SearchMineAsync(Employee, new TaskSearchQuery(Status: TaskItemStatus.Done));

         Assert.Equal([TaskItemStatus.Done], _reader.Criteria!.Statuses);
      }

      [Fact]
      public async Task Search_FlagsOverdueTasks()   // AC-3.6.5, BR-T12
      {
         _reader.Items =
         [
            Summary(TaskItemStatus.ToDo, Today.AddDays(-1)),
            Summary(TaskItemStatus.Done, Today.AddDays(-1)),
            Summary(TaskItemStatus.ToDo, Today),
            Summary(TaskItemStatus.ToDo, null)
         ];

         var result = await _service.SearchAsync(Admin, new TaskSearchQuery());

         Assert.Equal([true, false, false, false], result.Items.Select(item => item.IsOverdue));
      }

      [Fact]
      public async Task Get_WhenNotVisible_IsNotFound()   // AC-3.8.2
      {
         await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(Employee, Guid.NewGuid()));

         Assert.Equal(Employee.UserId, _reader.DetailsVisibleToUserId);
      }

      [Theory]
      [InlineData(false, false, true)]
      [InlineData(true, false, false)]
      [InlineData(false, true, false)]
      public async Task Comments_SayWhatTheUserCanDoWithThem(bool taskArchived, bool projectArchived, bool isMutable)   // AC-4.2.2, BR-C2, BR-C3, BR-C4
      {
         _reader.Details = Details(taskArchived, projectArchived, Comment(Employee.UserId), Comment(Admin.UserId));

         var forEmployee = await _service.GetCommentsAsync(Employee, Guid.NewGuid());
         var forAdmin = (await _service.GetAsync(Admin, Guid.NewGuid())).Comments;

         Assert.Equal([(isMutable, isMutable), (false, false)], forEmployee.Select(comment => (comment.CanEdit, comment.CanDelete)));
         Assert.Equal([(false, isMutable), (isMutable, isMutable)], forAdmin.Select(comment => (comment.CanEdit, comment.CanDelete)));
      }

      [Fact]
      public async Task GetComments_WhenTaskIsNotVisible_IsNotFound()   // §4
      {
         await Assert.ThrowsAsync<NotFoundException>(() => _service.GetCommentsAsync(Employee, Guid.NewGuid()));

         Assert.Equal(Employee.UserId, _reader.DetailsVisibleToUserId);
      }

      private static TaskCommentSummary Comment(Guid authorId)
         => new(Guid.NewGuid(), authorId, "Ana Popescu", "Looks good", Now, null);

      private static TaskDetails Details(bool isArchived, bool isProjectArchived, params TaskCommentSummary[] comments)
         => new(
            Guid.NewGuid(), Guid.NewGuid(), "Website", "Write tests", null, null, null, Admin.UserId, "Paul Popescu",
            TaskItemStatus.ToDo, TaskPriority.Medium, null, Now, Now, null, isArchived, isProjectArchived, comments);

      private static TaskSummary Summary(TaskItemStatus status, DateOnly? dueDate)
         => new(Guid.NewGuid(), "Write tests", Guid.NewGuid(), "Website", null, null, status, TaskPriority.Medium, dueDate);

      private sealed class StubReader : ITaskReader
      {
         public TaskSearchCriteria? Criteria { get; private set; }

         public Guid? DetailsVisibleToUserId { get; private set; }

         public IReadOnlyList<TaskSummary> Items { get; set; } = [];

         public TaskDetails? Details { get; set; }

         public Task<TaskSearchPage> SearchAsync(TaskSearchCriteria criteria, CancellationToken cancellationToken = default)
         {
            Criteria = criteria;
            return Task.FromResult(new TaskSearchPage(Items, Items.Count));
         }

         public Task<TaskDetails?> GetDetailsAsync(Guid taskId, Guid? visibleToUserId, CancellationToken cancellationToken = default)
         {
            DetailsVisibleToUserId = visibleToUserId;
            return Task.FromResult(Details);
         }
      }
   }
}
