namespace TeamFlow.Application.Common
{
   /// <summary>
   /// Paging limits shared by every list (AC-PG-1, AC-PG-2).
   /// </summary>
   public static class Paging
   {
      public const int DefaultPage = 1;
      public const int DefaultPageSize = 20;
      public const int MaxPageSize = 100;

      /// <summary>
      /// Returns the errors instead of throwing, so a caller can add errors for its own filters.
      /// </summary>
      public static Dictionary<string, string[]> Validate(int page, int pageSize)
      {
         var errors = new Dictionary<string, string[]>();
         if (page < 1)
         {
            errors["Page"] = ["Page must be at least 1."];
         }

         if (pageSize is < 1 or > MaxPageSize)
         {
            errors["PageSize"] = [$"Page size must be between 1 and {MaxPageSize}."];
         }

         return errors;
      }
   }
}
