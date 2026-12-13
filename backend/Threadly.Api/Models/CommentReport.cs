namespace Threadly.Api.Models;

public sealed class CommentReport
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CommentId { get; set; }
    public Comment Comment { get; set; } = null!;
    public Guid ReporterId { get; set; }
    public required string Reason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DismissedAt { get; set; }
    public Guid? DismissedById { get; set; }
}
