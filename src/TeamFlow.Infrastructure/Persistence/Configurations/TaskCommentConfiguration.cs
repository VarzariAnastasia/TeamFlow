using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeamFlow.Domain.Entities;

namespace TeamFlow.Infrastructure.Persistence.Configurations
{
   internal sealed class TaskCommentConfiguration : IEntityTypeConfiguration<TaskComment>
   {
      public void Configure(EntityTypeBuilder<TaskComment> builder)
      {
         builder.Property(comment => comment.Id).ValueGeneratedNever();
         builder.Property(comment => comment.Content).HasMaxLength(TaskComment.ContentMaxLength);

         builder.HasOne<TaskItem>()
            .WithMany()
            .HasForeignKey(comment => comment.TaskId)
            .OnDelete(DeleteBehavior.Cascade);

         builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(comment => comment.UserId)
            .OnDelete(DeleteBehavior.Restrict);
      }
   }
}
