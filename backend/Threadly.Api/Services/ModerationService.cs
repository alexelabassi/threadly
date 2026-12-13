using Microsoft.EntityFrameworkCore;
using Npgsql;
using Threadly.Api.Data;
using Threadly.Api.Data.Configurations;
using Threadly.Api.DTOs.Moderation;
using Threadly.Api.DTOs.Posts;
using Threadly.Api.Middleware;
using Threadly.Api.Models;

namespace Threadly.Api.Services;

public sealed class ModerationService(ApplicationDbContext db, CommunityService communities)
{
    public async Task ReportAsync(Guid postId, Guid reporterId, ReportPostRequest request, CancellationToken ct)
    {
        var post = await db.PublicPosts.Where(p => p.Id == postId)
            .Select(p => new { p.CommunityId }).SingleOrDefaultAsync(ct)
            ?? throw new ApiException(404, "This post could not be found.");

        if (post.CommunityId is null)
            throw new ApiException(400, "Only community posts can be reported.");

        const string duplicate = "You already have a pending report for this post.";
        if (await db.PostReports.AnyAsync(r => r.PostId == postId && r.ReporterId == reporterId && r.DismissedAt == null, ct))
            throw new ApiException(409, duplicate);

        db.PostReports.Add(new PostReport { PostId = postId, ReporterId = reporterId, Reason = request.Reason });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: PostReportConfiguration.PendingReportIndex
        })
        {
            throw new ApiException(409, duplicate);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "FK_PostReports_Posts_PostId"
        })
        {
            throw new ApiException(404, "This post could not be found.");
        }
    }

    public async Task<PageResult<PostReportDto>> ListReportsAsync(
        Guid communityId, Guid moderatorId, PaginationQuery page, CancellationToken ct)
    {
        await EnsureModeratorAsync(communityId, moderatorId, ct);
        var reports = PendingReports(communityId);
        var count = await reports.CountAsync(ct);
        var items = await reports.OrderBy(r => r.CreatedAt).ThenBy(r => r.Id)
            .Skip((page.Page - 1) * page.PageSize).Take(page.PageSize)
            .Select(r => new PostReportDto(
                r.Id, r.PostId, r.Post.Title, new AuthorDto(r.Post.AuthorId, r.Post.Author.UserName!),
                r.Reason, r.CreatedAt))
            .ToListAsync(ct);

        return new PageResult<PostReportDto>(items, count, page.Page, page.PageSize);
    }

    public async Task DismissAsync(Guid communityId, Guid reportId, Guid moderatorId, CancellationToken ct)
    {
        await EnsureModeratorAsync(communityId, moderatorId, ct);
        var now = DateTime.UtcNow;
        var affected = await PendingReports(communityId).Where(r => r.Id == reportId)
            .ExecuteUpdateAsync(set => set.SetProperty(r => r.DismissedAt, now)
                .SetProperty(r => r.DismissedById, moderatorId), ct);

        if (affected == 0)
            throw new ApiException(404, "This report is no longer in the moderation queue.");
    }

    public async Task RemovePostAsync(Guid communityId, Guid postId, Guid moderatorId, CancellationToken ct)
    {
        await EnsureModeratorAsync(communityId, moderatorId, ct);
        var now = DateTime.UtcNow;
        var affected = await db.Posts
            .Where(p => p.Id == postId && p.CommunityId == communityId && p.RemovedAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.RemovedAt, now)
                .SetProperty(p => p.RemovedById, moderatorId), ct);

        if (affected == 0)
            throw new ApiException(404, "This post could not be found in the community.");
    }

    public async Task ReportCommentAsync(Guid postId, Guid commentId, Guid reporterId,
        ReportCommentRequest request, CancellationToken ct)
    {
        var comment = await db.Comments.Where(c => c.Id == commentId && c.PostId == postId &&
                db.PublicPosts.Any(p => p.Id == c.PostId))
            .Select(c => new { c.Post.CommunityId, c.AuthorId }).SingleOrDefaultAsync(ct)
            ?? throw new ApiException(404, "This comment could not be found.");
        if (comment.CommunityId is null)
            throw new ApiException(400, "Only community comments can be reported.");
        if (comment.AuthorId == reporterId)
            throw new ApiException(400, "You cannot report your own comment.");

        const string duplicate = "You already have a pending report for this comment.";
        if (await db.CommentReports.AnyAsync(r => r.CommentId == commentId && r.ReporterId == reporterId && r.DismissedAt == null, ct))
            throw new ApiException(409, duplicate);

        db.CommentReports.Add(new CommentReport { CommentId = commentId, ReporterId = reporterId, Reason = request.Reason });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: CommentReportConfiguration.PendingReportIndex
        })
        {
            throw new ApiException(409, duplicate);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "FK_CommentReports_Comments_CommentId"
        })
        {
            throw new ApiException(404, "This comment could not be found.");
        }
    }

    public async Task<PageResult<CommentReportDto>> ListCommentReportsAsync(
        Guid communityId, Guid moderatorId, PaginationQuery page, CancellationToken ct)
    {
        await EnsureModeratorAsync(communityId, moderatorId, ct);
        var reports = PendingCommentReports(communityId);
        var count = await reports.CountAsync(ct);
        var items = await reports.OrderBy(r => r.CreatedAt).ThenBy(r => r.Id)
            .Skip((page.Page - 1) * page.PageSize).Take(page.PageSize)
            .Select(r => new CommentReportDto(r.Id, r.CommentId, r.Comment.PostId, r.Comment.Post.Title,
                r.Comment.Content, new AuthorDto(r.Comment.AuthorId, r.Comment.Author.UserName!), r.Reason, r.CreatedAt))
            .ToListAsync(ct);
        return new PageResult<CommentReportDto>(items, count, page.Page, page.PageSize);
    }

    public async Task DismissCommentReportAsync(Guid communityId, Guid reportId, Guid moderatorId, CancellationToken ct)
    {
        await EnsureModeratorAsync(communityId, moderatorId, ct);
        var now = DateTime.UtcNow;
        var affected = await PendingCommentReports(communityId).Where(r => r.Id == reportId)
            .ExecuteUpdateAsync(set => set.SetProperty(r => r.DismissedAt, now)
                .SetProperty(r => r.DismissedById, moderatorId), ct);
        if (affected == 0)
            throw new ApiException(404, "This report is no longer in the moderation queue.");
    }

    public async Task RemoveCommentAsync(Guid communityId, Guid commentId, Guid moderatorId, CancellationToken ct)
    {
        await EnsureModeratorAsync(communityId, moderatorId, ct);
        // Comments already use permanent deletion; their reports are removed by the foreign key cascade.
        var affected = await db.Comments.Where(c => c.Id == commentId &&
                db.PublicPosts.Any(p => p.Id == c.PostId && p.CommunityId == communityId))
            .ExecuteDeleteAsync(ct);
        if (affected == 0)
            throw new ApiException(404, "This comment could not be found in the community.");
    }

    private IQueryable<CommentReport> PendingCommentReports(Guid communityId) =>
        db.CommentReports.Where(r => r.DismissedAt == null &&
            r.Comment.Post.CommunityId == communityId && r.Comment.Post.RemovedAt == null);

    public async Task<IReadOnlyList<AuthorDto>> ListModeratorsAsync(Guid communityId, Guid ownerId, CancellationToken ct)
    {
        await EnsureOwnerAsync(communityId, ownerId, ct);
        return await db.CommunityMembers
            .Where(m => m.CommunityId == communityId && m.IsModerator && m.UserId != ownerId)
            .OrderBy(m => m.User.NormalizedUserName)
            .Select(m => new AuthorDto(m.UserId, m.User.UserName!)).ToListAsync(ct);
    }

    public async Task SetModeratorAsync(Guid communityId, string username, Guid ownerId, bool enabled, CancellationToken ct)
    {
        await EnsureOwnerAsync(communityId, ownerId, ct);
        var normalized = username.Trim().ToUpperInvariant();
        var affected = await db.CommunityMembers
            .Where(m => m.CommunityId == communityId && m.UserId != ownerId && m.User.NormalizedUserName == normalized)
            .ExecuteUpdateAsync(set => set.SetProperty(m => m.IsModerator, enabled), ct);

        if (affected == 0)
            throw new ApiException(404, "Choose a member of this community other than the owner.");
    }

    private IQueryable<PostReport> PendingReports(Guid communityId) =>
        db.PostReports.Where(r => r.DismissedAt == null && r.Post.CommunityId == communityId && r.Post.RemovedAt == null);

    private async Task EnsureModeratorAsync(Guid communityId, Guid userId, CancellationToken ct)
    {
        var community = await communities.GetAsync(communityId, userId, ct);
        if (!community.CanModerate)
            throw new ApiException(403, "Only this community’s moderators can take this action.");
    }

    private async Task EnsureOwnerAsync(Guid communityId, Guid userId, CancellationToken ct)
    {
        var community = await communities.GetAsync(communityId, userId, ct);
        if (community.Owner.Id != userId)
            throw new ApiException(403, "Only the community owner can manage moderators.");
    }
}
