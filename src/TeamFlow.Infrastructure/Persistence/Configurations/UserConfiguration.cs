using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeamFlow.Domain.Entities;

namespace TeamFlow.Infrastructure.Persistence.Configurations
{
   internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
   {
      public const string EmailIndexName = "IX_Users_Email";

      public void Configure(EntityTypeBuilder<User> builder)
      {
         builder.Property(user => user.Id).ValueGeneratedNever();
         builder.Property(user => user.FirstName).HasMaxLength(User.NameMaxLength);
         builder.Property(user => user.LastName).HasMaxLength(User.NameMaxLength);
         builder.Property(user => user.Email).HasMaxLength(User.EmailMaxLength);

         // BR-U2
         builder.HasIndex(user => user.Email).IsUnique().HasDatabaseName(EmailIndexName);
      }
   }
}
