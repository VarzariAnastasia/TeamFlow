using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace TeamFlow.Api.Errors
{
   /// <summary>
   /// Requests that cannot be read, such as an unknown enum value or malformed JSON.
   /// </summary>
   internal static class InvalidRequest
   {
      private const string JsonPathPrefix = "$.";

      public static IActionResult ToResponse(ActionContext context)
      {
         // JSON errors are reported as "$.role". Use the plain camelCase name, like every other validation error.
         var errors = new ModelStateDictionary();
         foreach (var (key, entry) in context.ModelState)
         {
            var field = key.StartsWith(JsonPathPrefix, StringComparison.Ordinal) ? key[JsonPathPrefix.Length..] : key;
            foreach (var error in entry.Errors)
            {
               errors.TryAddModelError(JsonNamingPolicy.CamelCase.ConvertName(field), error.ErrorMessage.Length > 0 ? error.ErrorMessage : "The value is not valid.");
            }
         }

         var problem = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>()
            .CreateValidationProblemDetails(
               context.HttpContext,
               errors,
               StatusCodes.Status400BadRequest,
               title: "One or more fields are invalid");

         return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
      }
   }
}
