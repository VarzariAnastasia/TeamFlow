using TeamFlow.Application.Abstractions;

namespace TeamFlow.Application.UnitTests.Fakes
{
   /// <summary>
   /// Remembers what it was asked for and returns what the test prepared.
   /// </summary>
   public sealed class StubTaskReader : ITaskReader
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
