namespace Threadly.Api.Models;

public sealed class Comment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Content { get; set; }
    public Guid PostId { get; set; }
    public Post Post { get; set; } = null!;
    public Guid AuthorId { get; set; }
    public ApplicationUser Author { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
