using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeamFlow.Domain.Entities;

namespace TeamFlow.Infrastructure.Persistence.Configurations
{
   internal sealed class ProjectMemberConfiguration : IEntityTypeConfiguration<ProjectMember>
   {
      public const string PrimaryKeyName = "PK_ProjectMembers";

      public void Configure(EntityTypeBuilder<ProjectMember> builder)
      {
         builder.ToTable("ProjectMembers");

         // BR-P11. The primary key is also the unique index on ProjectId and UserId.
         builder.HasKey(member => new { member.ProjectId, member.UserId }).HasName(PrimaryKeyName);

         builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(member => member.UserId)
            .OnDelete(DeleteBehavior.Restrict);
      }
   }
}
