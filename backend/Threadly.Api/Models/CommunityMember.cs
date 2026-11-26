namespace Threadly.Api.Models;

public sealed class CommunityMember
{
    public Guid CommunityId { get; set; }
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;
    public bool IsModerator { get; set; }
}
