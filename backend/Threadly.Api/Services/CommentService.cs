using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Threadly.Api.Data;
using Threadly.Api.DTOs.Comments;
using Threadly.Api.DTOs.Posts;
using Threadly.Api.Middleware;
using Threadly.Api.Models;

namespace Threadly.Api.Services;

public sealed class CommentService(ApplicationDbContext db)
{
    private static readonly Expression<Func<Comment, CommentDto>> Projection = c => new CommentDto(
        c.Id, c.PostId, c.Content, new AuthorDto(c.AuthorId, c.Author.UserName!), c.CreatedAt, c.UpdatedAt);

    public async Task<PageResult<CommentDto>> ListAsync(Guid postId, PaginationQuery query, CancellationToken ct)
    {
        await EnsurePostVisibleAsync(postId, ct);
        var comments = db.Comments.AsNoTracking().Where(c => c.PostId == postId);
        var count = await comments.CountAsync(ct);
        var items = await comments.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).Select(Projection).ToListAsync(ct);
        return new PageResult<CommentDto>(items, count, query.Page, query.PageSize);
    }

    public async Task<CommentDto> GetAsync(Guid postId, Guid id, CancellationToken ct)
    {
        await EnsurePostVisibleAsync(postId, ct);
        return await db.Comments.AsNoTracking().Where(c => c.PostId == postId && c.Id == id)
            .Select(Projection).SingleOrDefaultAsync(ct)
            ?? throw new ApiException(404, "This comment could not be found.");
    }

    public async Task<CommentDto> CreateAsync(Guid postId, CommentRequest request, Guid userId, CancellationToken ct)
    {
        var post = await db.PublicPosts.AsNoTracking().SingleOrDefaultAsync(p => p.Id == postId, ct)
            ?? throw new ApiException(404, "This post could not be found.");
        if (post.CommunityId is Guid communityId && !await db.CommunityMembers
                .AnyAsync(m => m.CommunityId == communityId && m.UserId == userId, ct))
            throw new ApiException(403, "Join this community before commenting.");

        var comment = new Comment { PostId = postId, AuthorId = userId, Content = request.Content.Trim() };
        db.Comments.Add(comment);
        await db.SaveChangesAsync(ct);
        return await GetAsync(postId, comment.Id, ct);
    }

    public async Task<CommentDto> UpdateAsync(Guid postId, Guid id, CommentRequest request, Guid userId, CancellationToken ct)
    {
        var comment = await GetOwnedAsync(postId, id, userId, ct);
        comment.Content = request.Content.Trim();
        comment.UpdatedAt = DateTime.UtcNow;
        await SaveChangesAsync(ct);
        return await GetAsync(postId, id, ct);
    }

    public async Task DeleteAsync(Guid postId, Guid id, Guid userId, CancellationToken ct)
    {
        db.Comments.Remove(await GetOwnedAsync(postId, id, userId, ct));
        await SaveChangesAsync(ct);
    }

    private async Task EnsurePostVisibleAsync(Guid postId, CancellationToken ct)
    {
        if (!await db.PublicPosts.AnyAsync(p => p.Id == postId, ct))
            throw new ApiException(404, "This post could not be found.");
    }

    private async Task<Comment> GetOwnedAsync(Guid postId, Guid id, Guid userId, CancellationToken ct)
    {
        await EnsurePostVisibleAsync(postId, ct);
        var comment = await db.Comments.SingleOrDefaultAsync(c => c.PostId == postId && c.Id == id, ct)
            ?? throw new ApiException(404, "This comment could not be found.");
        if (comment.AuthorId != userId)
            throw new ApiException(403, "Only the author can change this comment.");
        return comment;
    }

    private async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ApiException(404, "This comment is no longer available.");
        }
    }
}
