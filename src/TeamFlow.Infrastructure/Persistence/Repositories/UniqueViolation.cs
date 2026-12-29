using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace TeamFlow.Infrastructure.Persistence.Repositories
{
   internal static class UniqueViolation
   {
      private const int DuplicateIndexRow = 2601;
      private const int DuplicateConstraintKey = 2627;

      public static bool IsUniqueViolationOf(this DbUpdateException exception, string indexOrKeyName)
         => exception.InnerException is SqlException { Number: DuplicateIndexRow or DuplicateConstraintKey } sql
            && sql.Message.Contains(indexOrKeyName, StringComparison.Ordinal);
   }
}
