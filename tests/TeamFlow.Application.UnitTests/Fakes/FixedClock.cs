namespace TeamFlow.Application.UnitTests.Fakes
{
   public sealed class FixedClock : TimeProvider
   {
      private readonly DateTimeOffset _utcNow;

      public FixedClock(DateTime utcNow)
      {
         _utcNow = new DateTimeOffset(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc));
      }

      public override DateTimeOffset GetUtcNow() => _utcNow;
   }
}
