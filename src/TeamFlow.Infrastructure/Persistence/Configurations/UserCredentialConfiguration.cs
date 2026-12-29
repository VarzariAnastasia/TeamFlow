using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeamFlow.Domain.Entities;

namespace TeamFlow.Infrastructure.Persistence.Configurations
{
   internal sealed class UserCredentialConfiguration : IEntityTypeConfiguration<UserCredential>
   {
      public void Configure(EntityTypeBuilder<UserCredential> builder)
      {
         builder.HasKey(credential => credential.UserId);
         builder.Property(credential => credential.UserId).ValueGeneratedNever();
         builder.Property(credential => credential.PasswordHash).HasMaxLength(256);

         builder.HasOne<User>()
            .WithOne()
            .HasForeignKey<UserCredential>(credential => credential.UserId)
            .OnDelete(DeleteBehavior.Cascade);
      }
   }
}
