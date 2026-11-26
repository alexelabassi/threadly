using System.ComponentModel.DataAnnotations;
using Threadly.Api.DTOs.Posts;

namespace Threadly.Api.DTOs.Moderation;

public sealed record ReportPostRequest(
    [Required(ErrorMessage = "Enter a reason for reporting this post."),
     StringLength(500, ErrorMessage = "Keep the report reason to 500 characters or fewer.")] string Reason)
{
    public string Reason { get; init; } = Reason?.Trim()!;
}

public sealed record PostReportDto(
    Guid Id, Guid PostId, string PostTitle, AuthorDto PostAuthor, string Reason, DateTime CreatedAt);
