namespace Threadly.Api.Models;

public sealed class Community
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public required string NormalizedName { get; set; }
    public required string Description { get; set; }
    public bool IsPublic { get; set; } = true;
    public Guid OwnerId { get; set; }
    public ApplicationUser Owner { get; set; } = null!;
    public ICollection<CommunityMember> Members { get; set; } = [];
}
