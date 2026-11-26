using Microsoft.EntityFrameworkCore;
using Npgsql;
using Threadly.Api.Data;
using Threadly.Api.DTOs.Communities;
using Threadly.Api.DTOs.Posts;
using Threadly.Api.Middleware;
using Threadly.Api.Models;

namespace Threadly.Api.Services;

public sealed class CommunityService(ApplicationDbContext db)
{
    public async Task<IReadOnlyList<CommunityDto>> ListAsync(string? search, Guid? viewerId, CancellationToken ct)
    {
        var communities = db.Communities.Where(c => c.IsPublic);
        var name = search?.Trim().ToUpperInvariant();
        if (!string.IsNullOrEmpty(name))
            communities = communities.Where(c => c.NormalizedName.Contains(name));

        return await Summaries(communities.OrderBy(c => c.NormalizedName), viewerId).ToListAsync(ct);
    }

    public async Task<CommunityDto> GetAsync(Guid id, Guid? viewerId, CancellationToken ct) =>
        await Summaries(db.Communities.Where(c => c.Id == id && c.IsPublic), viewerId).SingleOrDefaultAsync(ct)
        ?? throw new ApiException(404, "This community could not be found.");

    public async Task<CommunityDto> CreateAsync(CommunityRequest request, Guid userId, CancellationToken ct)
    {
        var normalizedName = request.Name.ToUpperInvariant();
        if (await db.Communities.AnyAsync(c => c.NormalizedName == normalizedName, ct))
            throw new ApiException(409, "That community name is already in use.");

        var community = new Community
        {
            Name = request.Name,
            NormalizedName = normalizedName,
            Description = request.Description,
            OwnerId = userId,
            Members = [new CommunityMember { UserId = userId }]
        };
        db.Communities.Add(community);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsDuplicate(ex, "IX_Communities_NormalizedName"))
        {
            throw new ApiException(409, "That community name is already in use.");
        }

        return await GetAsync(community.Id, userId, ct);
    }

    public async Task<CommunityDto> JoinAsync(Guid id, Guid userId, CancellationToken ct)
    {
        var community = await GetAsync(id, userId, ct);
        if (community.IsMember)
            throw new ApiException(409, "You are already a member of this community.");

        db.CommunityMembers.Add(new CommunityMember { CommunityId = id, UserId = userId });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsDuplicate(ex, "PK_CommunityMembers"))
        {
            throw new ApiException(409, "You are already a member of this community.");
        }

        return await GetAsync(id, userId, ct);
    }

    public async Task<CommunityDto> LeaveAsync(Guid id, Guid userId, CancellationToken ct)
    {
        var community = await GetAsync(id, userId, ct);
        if (!community.IsMember || await db.CommunityMembers
                .Where(m => m.CommunityId == id && m.UserId == userId)
                .ExecuteDeleteAsync(ct) == 0)
            throw new ApiException(409, "You are not a member of this community.");

        return await GetAsync(id, userId, ct);
    }

    public async Task EnsurePublicAsync(Guid id, CancellationToken ct)
    {
        if (!await db.Communities.AnyAsync(c => c.Id == id && c.IsPublic, ct))
            throw new ApiException(404, "This community could not be found.");
    }

    private static IQueryable<CommunityDto> Summaries(IQueryable<Community> communities, Guid? viewerId) =>
        communities.Select(c => new CommunityDto(
            c.Id, c.Name, c.Description, new AuthorDto(c.OwnerId, c.Owner.UserName!),
            c.Members.Count, c.Members.Any(m => m.UserId == viewerId),
            c.OwnerId == viewerId || c.Members.Any(m => m.UserId == viewerId && m.IsModerator)));

    private static bool IsDuplicate(DbUpdateException exception, string constraint) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgres
        && postgres.ConstraintName == constraint;
}
