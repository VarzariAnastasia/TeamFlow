namespace TeamFlow.Application.Exceptions
{
   public sealed class FieldValidationException : Exception
   {
      public FieldValidationException(IReadOnlyDictionary<string, string[]> errors)
         : base("One or more fields are invalid.")
      {
         Errors = errors.ToDictionary(pair => pair.Key, pair => (string[])pair.Value.Clone());
      }

      public IReadOnlyDictionary<string, string[]> Errors { get; }

      public static FieldValidationException For(string field, string message)
         => new(new Dictionary<string, string[]> { [field] = [message] });
   }

   /// <summary>
   /// AC-6.1.2. The message is always the same, so it never reveals what was wrong.
   /// </summary>
   public sealed class InvalidCredentialsException : Exception
   {
      public InvalidCredentialsException() : base("The email or password is incorrect.")
      {
      }
   }

   public sealed class ForbiddenException : Exception
   {
      public ForbiddenException(string message) : base(message)
      {
      }
   }

   public sealed class NotFoundException : Exception
   {
      public NotFoundException(string message) : base(message)
      {
      }
   }

   public sealed class ConflictException : Exception
   {
      public ConflictException(string message) : base(message)
      {
      }
   }
}
