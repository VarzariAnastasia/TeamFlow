using System.ComponentModel.DataAnnotations;
using TeamFlow.Application.Exceptions;
using TeamFlow.Domain.Entities;
using TeamFlow.Domain.Enums;

namespace TeamFlow.Application.Users
{
   internal sealed record ValidatedUserInput(string FirstName, string LastName, string Email, UserRole Role);

   internal static class UserValidator
   {
      private static readonly EmailAddressAttribute EmailFormat = new();

      public const int PasswordMinLength = 8;
      public const int PasswordMaxLength = 128;

      public static ValidatedUserInput Validate(CreateUserCommand command)
      {
         var errors = new Dictionary<string, List<string>>();
         if (string.IsNullOrWhiteSpace(command.Password))
         {
            Add(errors, "Password", "Password is required.");
         }
         else if (command.Password.Length is < PasswordMinLength or > PasswordMaxLength)
         {
            Add(errors, "Password", $"Password must be between {PasswordMinLength} and {PasswordMaxLength} characters.");
         }

         return Validate(command.FirstName, command.LastName, command.Email, command.Role, errors);
      }

      public static ValidatedUserInput Validate(UpdateUserCommand command)
         => Validate(command.FirstName, command.LastName, command.Email, command.Role, new Dictionary<string, List<string>>());

      private static ValidatedUserInput Validate(
         string? firstName,
         string? lastName,
         string? email,
         UserRole? role,
         Dictionary<string, List<string>> errors)
      {
         var normalizedFirstName = NormalizeName(firstName, "FirstName", "First name", errors);
         var normalizedLastName = NormalizeName(lastName, "LastName", "Last name", errors);
         var normalizedEmail = NormalizeEmail(email, errors);

         if (role is null)
         {
            Add(errors, "Role", "Role is required.");
         }
         else if (!Enum.IsDefined(role.Value))
         {
            Add(errors, "Role", "Role is not a valid user role.");
         }

         if (errors.Count > 0)
         {
            throw new FieldValidationException(errors.ToDictionary(
               pair => pair.Key,
               pair => pair.Value.ToArray()));
         }

         return new ValidatedUserInput(normalizedFirstName!, normalizedLastName!, normalizedEmail!, role!.Value);
      }

      private static string? NormalizeName(
         string? value,
         string field,
         string label,
         Dictionary<string, List<string>> errors)
      {
         var trimmed = value?.Trim();
         if (string.IsNullOrWhiteSpace(trimmed))
         {
            Add(errors, field, $"{label} is required.");
            return null;
         }

         if (trimmed.Length > User.NameMaxLength)
         {
            Add(errors, field, $"{label} cannot exceed {User.NameMaxLength} characters.");
            return null;
         }

         return trimmed;
      }

      private static string? NormalizeEmail(string? email, Dictionary<string, List<string>> errors)
      {
         var trimmed = email?.Trim();
         if (string.IsNullOrWhiteSpace(trimmed))
         {
            Add(errors, "Email", "Email is required.");
            return null;
         }

         if (trimmed.Length > User.EmailMaxLength)
         {
            Add(errors, "Email", $"Email cannot exceed {User.EmailMaxLength} characters.");
            return null;
         }

         if (!EmailFormat.IsValid(trimmed))
         {
            Add(errors, "Email", "Email is not a valid email address.");
            return null;
         }

         return trimmed.ToLowerInvariant();
      }

      private static void Add(Dictionary<string, List<string>> errors, string field, string message)
      {
         if (!errors.TryGetValue(field, out var messages))
         {
            messages = new List<string>();
            errors[field] = messages;
         }

         messages.Add(message);
      }
   }
}
