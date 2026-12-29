using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeamFlow.Domain.Entities;

namespace TeamFlow.Infrastructure.Persistence.Configurations
{
   internal sealed class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
   {
      public void Configure(EntityTypeBuilder<TaskItem> builder)
      {
         builder.Property(task => task.Id).ValueGeneratedNever();
         builder.Property(task => task.Title).HasMaxLength(TaskItem.TitleMaxLength);
         builder.Property(task => task.Description).HasMaxLength(TaskItem.DescriptionMaxLength);

         builder.HasOne<Project>()
            .WithMany()
            .HasForeignKey(task => task.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

         builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(task => task.AssignedToUserId)
            .OnDelete(DeleteBehavior.Restrict);

         builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(task => task.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
      }
   }
}
