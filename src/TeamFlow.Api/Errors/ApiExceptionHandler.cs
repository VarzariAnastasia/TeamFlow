using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TeamFlow.Application.Exceptions;
using TeamFlow.Domain.Exceptions;

namespace TeamFlow.Api.Errors
{
   /// <summary>
   /// Turns exceptions into the status codes of §6.1, always as ProblemDetails (AC-API-2).
   /// </summary>
   public sealed class ApiExceptionHandler : IExceptionHandler
   {
      private readonly IProblemDetailsService _problems;
      private readonly ILogger<ApiExceptionHandler> _logger;

      public ApiExceptionHandler(IProblemDetailsService problems, ILogger<ApiExceptionHandler> logger)
      {
         _problems = problems;
         _logger = logger;
      }

      public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
      {
         var problem = ToProblem(exception);
         if (problem.Status == StatusCodes.Status500InternalServerError)
         {
            // AC-API-3. The same trace id is in the response.
            _logger.LogError(exception, "Unhandled exception. Trace id: {TraceId}", ApiErrors.TraceId(context));
         }

         context.Response.StatusCode = problem.Status!.Value;
         return await _problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem });
      }

      private static ProblemDetails ToProblem(Exception exception) => exception switch
      {
         FieldValidationException validation => Validation(validation),
         InvalidCredentialsException => Problem(StatusCodes.Status401Unauthorized, "Sign-in failed", exception.Message),
         ForbiddenException => Problem(StatusCodes.Status403Forbidden, "Forbidden", exception.Message),
         NotFoundException => Problem(StatusCodes.Status404NotFound, "Not found", exception.Message),
         BusinessRuleException or ConflictException => Problem(StatusCodes.Status409Conflict, "Conflict", exception.Message),
         // Never expose the exception message (§6.1).
         _ => Problem(StatusCodes.Status500InternalServerError, "An unexpected error occurred", detail: null)
      };

      private static ProblemDetails Validation(FieldValidationException exception)
      {
         var problem = Problem(StatusCodes.Status400BadRequest, "One or more fields are invalid", detail: null);
         problem.Extensions["errors"] = exception.Errors.ToDictionary(
            error => JsonNamingPolicy.CamelCase.ConvertName(error.Key),
            error => error.Value);
         return problem;
      }

      private static ProblemDetails Problem(int status, string title, string? detail)
         => new() { Status = status, Title = title, Detail = detail };
   }

   public static class ApiErrors
   {
      public static void AddApiErrors(this IServiceCollection services)
      {
         services.AddExceptionHandler<ApiExceptionHandler>();
         services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
            context.ProblemDetails.Extensions["traceId"] = TraceId(context.HttpContext));
      }

      public static string TraceId(HttpContext context) => Activity.Current?.Id ?? context.TraceIdentifier;
   }
}
