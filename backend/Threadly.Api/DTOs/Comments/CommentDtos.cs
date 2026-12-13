using System.ComponentModel.DataAnnotations;
using Threadly.Api.DTOs.Posts;

namespace Threadly.Api.DTOs.Comments;

public sealed record CommentRequest([Required, StringLength(5000)] string Content);

public sealed record CommentDto(
    Guid Id, Guid PostId, string Content, AuthorDto Author, DateTime CreatedAt, DateTime? UpdatedAt);
