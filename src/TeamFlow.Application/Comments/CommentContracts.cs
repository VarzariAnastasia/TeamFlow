namespace TeamFlow.Application.Comments
{
   /// <summary>
   /// Used both to add and to edit a comment.
   /// </summary>
   public sealed record SaveCommentCommand(string? Content);
}
