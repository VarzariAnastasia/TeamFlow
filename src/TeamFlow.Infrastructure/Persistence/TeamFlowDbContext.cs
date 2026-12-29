using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TeamFlow.Domain.Entities;

namespace TeamFlow.Infrastructure.Persistence
{
   public sealed class TeamFlowDbContext : DbContext
   {
      public TeamFlowDbContext(DbContextOptions<TeamFlowDbContext> options) : base(options)
      {
      }

      public DbSet<User> Users => Set<User>();
      public DbSet<Project> Projects => Set<Project>();
      public DbSet<TaskItem> Tasks => Set<TaskItem>();
      public DbSet<TaskComment> Comments => Set<TaskComment>();

      internal DbSet<UserCredential> UserCredentials => Set<UserCredential>();

      /// <summary>
      /// Saves, then ends the transaction started by GetForUpdateAsync, if there is one.
      /// </summary>
      internal async Task SaveAndCommitAsync(CancellationToken cancellationToken)
      {
         await SaveChangesAsync(cancellationToken);
         if (Database.CurrentTransaction is { } transaction)
         {
            await transaction.CommitAsync(cancellationToken);
            await transaction.DisposeAsync();
         }
      }

      protected override void OnModelCreating(ModelBuilder modelBuilder)
      {
         modelBuilder.ApplyConfigurationsFromAssembly(typeof(TeamFlowDbContext).Assembly);
         MarkTimestampsAsUtc(modelBuilder);
      }

      /// <summary>
      /// BR-X1. SQL Server does not store the DateTime kind, so CreatedAt, UpdatedAt and the other
      /// "...At" properties are marked as UTC when read. StartDate and EndDate are calendar dates and are left alone.
      /// </summary>
      private static void MarkTimestampsAsUtc(ModelBuilder modelBuilder)
      {
         var converter = new ValueConverter<DateTime, DateTime>(
            value => value,
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

         var timestamps = modelBuilder.Model.GetEntityTypes()
            .SelectMany(entity => entity.GetProperties())
            .Where(property => property.Name.EndsWith("At", StringComparison.Ordinal)
               && (property.ClrType == typeof(DateTime) || property.ClrType == typeof(DateTime?)));

         foreach (var property in timestamps)
         {
            property.SetValueConverter(converter);
         }
      }
   }
}
