using TeamFlow.Application.Abstractions;
using TeamFlow.Application.Authorization;
using TeamFlow.Application.Dashboard;
using TeamFlow.Application.Exceptions;
using TeamFlow.Application.Projects;
using TeamFlow.Application.Tasks;
using TeamFlow.Application.UnitTests.Fakes;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.UnitTests.Dashboard
{
   public class DashboardServiceTests
   {
      private static readonly DateTime Now = new(2026, 11, 23, 10, 0, 0, DateTimeKind.Utc);
      private static readonly Actor Admin = new(Guid.NewGuid(), UserRole.Administrator);
      private static readonly Actor Employee = new(Guid.NewGuid(), UserRole.Employee);

      private readonly StubDashboardReader _reader = new();
      private readonly StubTaskReader _tasks = new();
      private readonly DashboardService _service;

      public DashboardServiceTests()
      {
         _service = new DashboardService(_reader, new TaskQueryService(_tasks, new FixedClock(Now)));
      }

      [Fact]
      public async Task Summary_CountsMyTasksPerStatus_IncludingZero()   // AC-5.1.1, AC-5.1.2, AC-5.1.3
      {
         _reader.Counts = new DashboardCounts(
            3,
            new Dictionary<TaskItemStatus, int> { [TaskItemStatus.ToDo] = 2, [TaskItemStatus.InReview] = 1, [TaskItemStatus.Done] = 5 },
            []);

         var summary = await _service.GetSummaryAsync(Employee);

         Assert.Equal(3, summary.ActiveProjectCount);
         Assert.Equal(3, summary.MyOpenTaskCount);
         Assert.Equal(
            [
               new TaskStatusCountDto(TaskItemStatus.ToDo, 2),
               new TaskStatusCountDto(TaskItemStatus.InProgress, 0),
               new TaskStatusCountDto(TaskItemStatus.InReview, 1),
               new TaskStatusCountDto(TaskItemStatus.Done, 5)
            ],
            summary.MyTasksByStatus);
      }

      [Theory]
      [InlineData(15, 20, 75)]
      [InlineData(2, 3, 66)]
      [InlineData(0, 0, 0)]
      public async Task Summary_ShowsTheCompletionOfEachProject(int done, int total, int expected)   // AC-5.1.6, BR-P14
      {
         var id = Guid.NewGuid();
         _reader.Counts = _reader.Counts with { Projects = [new ProjectProgress(id, "Website", ProjectStatus.Active, total, done)] };

         var summary = await _service.GetSummaryAsync(Employee);

         Assert.Equal(new ProjectProgressDto(id, "Website", ProjectStatus.Active, expected), Assert.Single(summary.Projects));
      }

      [Fact]
      public async Task Summary_AsksForTheTenMostRecentlyUpdatedTasks()   // AC-5.1.5
      {
         _tasks.Items = [new TaskSummary(
            Guid.NewGuid(), "Write tests", Guid.NewGuid(), "Website", null, null, TaskItemStatus.Done, TaskPriority.Low, null, Now)];

         var summary = await _service.GetSummaryAsync(Employee);

         Assert.Equal(TaskSortField.UpdatedAt, _tasks.Criteria!.SortBy);
         Assert.True(_tasks.Criteria.Descending);
         Assert.Equal((1, 10), (_tasks.Criteria.Page, _tasks.Criteria.PageSize));
         Assert.Null(_tasks.Criteria.AssignedToUserId);
         Assert.Equal(Enum.GetValues<TaskItemStatus>(), _tasks.Criteria.Statuses);
         Assert.Equal(Now, Assert.Single(summary.RecentlyUpdatedTasks).UpdatedAt);
      }

      [Fact]
      public async Task Summary_LimitsEveryoneButAdministratorsToTheirProjects()   // §4
      {
         await _service.GetSummaryAsync(Employee);
         Assert.Equal((Employee.UserId, Employee.UserId), (_reader.UserId, _reader.VisibleToUserId));
         Assert.Equal(Employee.UserId, _tasks.Criteria!.VisibleToUserId);

         await _service.GetSummaryAsync(Admin);
         Assert.Equal((Admin.UserId, null), (_reader.UserId, _reader.VisibleToUserId));
         Assert.Null(_tasks.Criteria.VisibleToUserId);
      }

      [Fact]
      public async Task OverdueTasks_AreMineOnly_MostOverdueFirst()   // AC-5.1.4, BR-T12
      {
         await _service.GetOverdueTasksAsync(Employee, page: 2, pageSize: 5);

         Assert.Equal(Employee.UserId, _tasks.Criteria!.AssignedToUserId);
         Assert.True(_tasks.Criteria.IsOverdue);
         Assert.Equal(DateOnly.FromDateTime(Now), _tasks.Criteria.Today);
         Assert.Equal(TaskSortField.DueDate, _tasks.Criteria.SortBy);
         Assert.False(_tasks.Criteria.Descending);
         Assert.Equal((2, 5), (_tasks.Criteria.Page, _tasks.Criteria.PageSize));
      }

      [Fact]
      public async Task OverdueTasks_WithInvalidPaging_IsRejected()   // AC-PG-1, AC-PG-2
         => await Assert.ThrowsAsync<FieldValidationException>(() => _service.GetOverdueTasksAsync(Employee, page: 0));

      private sealed class StubDashboardReader : IDashboardReader
      {
         public DashboardCounts Counts { get; set; } = new(0, new Dictionary<TaskItemStatus, int>(), []);

         public Guid UserId { get; private set; }

         public Guid? VisibleToUserId { get; private set; }

         public Task<DashboardCounts> GetCountsAsync(Guid userId, Guid? visibleToUserId, CancellationToken cancellationToken = default)
         {
            UserId = userId;
            VisibleToUserId = visibleToUserId;
            return Task.FromResult(Counts);
         }
      }
   }
}
