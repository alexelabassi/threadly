using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Threadly.Api.Data;
using Threadly.Api.DTOs.Posts;
using Threadly.Api.Middleware;
using Threadly.Api.Models;

namespace Threadly.Api.Services;

public sealed class PostService(ApplicationDbContext db)
{
    private static readonly Expression<Func<Post, PostDto>> Projection = p => new PostDto(
        p.Id, p.Title, p.Content, new AuthorDto(p.AuthorId, p.Author.UserName!), p.CreatedAt, p.UpdatedAt,
        p.Community == null ? null : new PostCommunityDto(p.Community.Id, p.Community.Name), p.Comments.Count);

    public async Task<PageResult<PostDto>> ListAsync(PaginationQuery query, Guid? authorId, CancellationToken ct, Guid? communityId = null, Guid? joinedUserId = null)
    {
        var posts = db.PublicPosts.AsNoTracking();
        if (joinedUserId.HasValue)
        {
            posts = posts.Where(p => p.CommunityId != null && db.CommunityMembers
                .Any(m => m.CommunityId == p.CommunityId && m.UserId == joinedUserId.Value));
        }
        if (communityId.HasValue) posts = posts.Where(p => p.CommunityId == communityId.Value);
        if (authorId.HasValue) posts = posts.Where(p => p.AuthorId == authorId.Value);
        var count = await posts.CountAsync(ct);
        var items = await posts.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).Select(Projection).ToListAsync(ct);
        return new PageResult<PostDto>(items, count, query.Page, query.PageSize);
    }

    public async Task<PostDto> GetAsync(Guid id, CancellationToken ct) =>
        await db.PublicPosts.AsNoTracking().Where(p => p.Id == id).Select(Projection).SingleOrDefaultAsync(ct)
        ?? throw new ApiException(404, "This post could not be found.");

    public async Task<PostDto> CreateAsync(PostRequest request, Guid userId, CancellationToken ct, Guid? communityId = null)
    {
        var post = new Post { Title = request.Title.Trim(), Content = request.Content.Trim(), AuthorId = userId, CommunityId = communityId };
        db.Posts.Add(post);
        await db.SaveChangesAsync(ct);
        return await GetAsync(post.Id, ct);
    }

    public async Task<PostDto> UpdateAsync(Guid id, PostRequest request, Guid userId, CancellationToken ct)
    {
        var post = await GetOwnedAsync(id, userId, ct);
        post.Title = request.Title.Trim();
        post.Content = request.Content.Trim();
        post.UpdatedAt = DateTime.UtcNow;
        await SaveAuthorChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task DeleteAsync(Guid id, Guid userId, CancellationToken ct)
    {
        db.Posts.Remove(await GetOwnedAsync(id, userId, ct));
        await SaveAuthorChangesAsync(ct);
    }

    private async Task SaveAuthorChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ApiException(404, "This post is no longer available.");
        }
    }

    private async Task<Post> GetOwnedAsync(Guid id, Guid userId, CancellationToken ct)
    {
        var post = await db.PublicPosts.SingleOrDefaultAsync(p => p.Id == id, ct) ?? throw new ApiException(404, "This post could not be found.");
        if (post.AuthorId != userId) throw new ApiException(403, "Only the author can change this post.");
        return post;
    }
}
