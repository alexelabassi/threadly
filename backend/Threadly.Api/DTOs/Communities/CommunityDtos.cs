using System.ComponentModel.DataAnnotations;
using Threadly.Api.DTOs.Posts;

namespace Threadly.Api.DTOs.Communities;

public sealed record CommunityRequest(
    [Required, StringLength(50, MinimumLength = 3, ErrorMessage = "Use 3 to 50 characters for the community name."),
     RegularExpression(@"[A-Za-z0-9][A-Za-z0-9 _-]*", ErrorMessage = "Start with a letter or number and use only letters, numbers, spaces, hyphens, or underscores.")] string Name,
    [Required, StringLength(300, ErrorMessage = "Keep the description to 300 characters or fewer.")] string Description)
{
    public string Name { get; init; } = Name?.Trim()!;
    public string Description { get; init; } = Description?.Trim()!;
}

public sealed record CommunityDto(
    Guid Id, string Name, string Description, AuthorDto Owner, int MemberCount, bool IsMember, bool CanModerate);
