using System.ComponentModel.DataAnnotations;
using Threadly.Api.DTOs.Posts;

namespace Threadly.Api.DTOs.Moderation;

public sealed record ReportCommentRequest(
    [Required(ErrorMessage = "Enter a reason for reporting this comment."),
     StringLength(500, ErrorMessage = "Keep the report reason to 500 characters or fewer.")] string Reason)
{
    public string Reason { get; init; } = Reason?.Trim()!;
}

public sealed record CommentReportDto(
    Guid Id, Guid CommentId, Guid PostId, string PostTitle, string Content,
    AuthorDto CommentAuthor, string Reason, DateTime CreatedAt);
