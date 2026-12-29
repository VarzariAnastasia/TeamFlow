using System.ComponentModel.DataAnnotations;
using TeamFlow.Domain.Exceptions;

namespace TeamFlow.Domain.Entities
{
   public class User
   {
      public const int NameMaxLength = 100;
      public const int EmailMaxLength = 256;

      private static readonly EmailAddressAttribute EmailFormat = new();

      public Guid Id { get; private set; }
      public string FirstName { get; private set; }
      public string LastName { get; private set; }
      public string Email { get; private set; }
      public Enums.UserRole Role { get; private set; }
      public bool IsActive { get; private set; }
      public DateTime CreatedAt { get; private set; }

      public string FullName => $"{FirstName} {LastName}";

      // Used by EF Core when loading.
      private User()
      {
         FirstName = null!;
         LastName = null!;
         Email = null!;
      }

      public User(string firstName, string lastName, string email, Enums.UserRole role, DateTime now)
      {
         Id = Guid.NewGuid();
         FirstName = ValidateName(firstName, "First name");
         LastName = ValidateName(lastName, "Last name");
         Email = ValidateEmail(email);
         Role = role;
         IsActive = true;
         CreatedAt = now;
      }

      private static string ValidateName(string name, string fieldName)
      {
         var trimmedName = name?.Trim();

         if (string.IsNullOrWhiteSpace(trimmedName))
         {
            throw new BusinessRuleException($"{fieldName} cannot be empty.");
         }
         if (trimmedName.Length > NameMaxLength)
         {
            throw new BusinessRuleException($"{fieldName} cannot exceed {NameMaxLength} characters.");
         }
         return trimmedName;
      }

      private static string ValidateEmail(string email)
      {
         var trimmedEmail = email?.Trim();
         if (string.IsNullOrWhiteSpace(trimmedEmail))
         {
            throw new BusinessRuleException("User email cannot be empty.");
         }
         if (trimmedEmail.Length > EmailMaxLength)
         {
            throw new BusinessRuleException($"User email cannot exceed {EmailMaxLength} characters.");
         }
         if (!EmailFormat.IsValid(trimmedEmail))
         {
            throw new BusinessRuleException("User email is not a valid email address.");
         }

         return trimmedEmail.ToLowerInvariant();
      }

      public void ActivateUser()
      {
         if (IsActive)
         {
            return;
         }
         IsActive = true;
      }

      public void DeactivateUser()
      {
         if (!IsActive)
         {
            return;
         }

         IsActive = false;
      }

      public void UpdateUser(string firstName, string lastName, string email, Enums.UserRole role)
      {
         FirstName = ValidateName(firstName, "First name");
         LastName = ValidateName(lastName, "Last name");
         Email = ValidateEmail(email);
         Role = role;
      }
   }
}
