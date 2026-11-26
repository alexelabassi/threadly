using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Threadly.Api.DTOs.Communities;
using Threadly.Api.DTOs.Posts;
using Threadly.Api.Extensions;
using Threadly.Api.Services;

namespace Threadly.Api.Controllers;

[ApiController, Route("api/communities")]
public sealed class CommunitiesController(CommunityService communities, PostService posts) : ControllerBase
{
    private Guid? ViewerId => User.Identity?.IsAuthenticated == true ? User.UserId() : null;

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<IReadOnlyList<CommunityDto>>> List([FromQuery] string? q, CancellationToken ct) =>
        Ok(await communities.ListAsync(q, ViewerId, ct));

    [HttpGet("{id:guid}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<CommunityDto>> Get(Guid id, CancellationToken ct) =>
        Ok(await communities.GetAsync(id, ViewerId, ct));

    [HttpPost, Authorize]
    public async Task<ActionResult<CommunityDto>> Create(CommunityRequest request, CancellationToken ct)
    {
        var community = await communities.CreateAsync(request, User.UserId(), ct);
        return CreatedAtAction(nameof(Get), new { id = community.Id }, community);
    }

    [HttpPost("{id:guid}/membership"), Authorize]
    public async Task<ActionResult<CommunityDto>> Join(Guid id, CancellationToken ct) =>
        Ok(await communities.JoinAsync(id, User.UserId(), ct));

    [HttpDelete("{id:guid}/membership"), Authorize]
    public async Task<ActionResult<CommunityDto>> Leave(Guid id, CancellationToken ct) =>
        Ok(await communities.LeaveAsync(id, User.UserId(), ct));

    [HttpGet("{id:guid}/posts")]
    public async Task<ActionResult<PageResult<PostDto>>> ListPosts(Guid id, [FromQuery] PaginationQuery query, CancellationToken ct)
    {
        await communities.EnsurePublicAsync(id, ct);
        return Ok(await posts.ListAsync(query, null, ct, id));
    }

    [HttpPost("{id:guid}/posts"), Authorize]
    public async Task<ActionResult<PostDto>> CreatePost(Guid id, PostRequest request, CancellationToken ct)
    {
        var userId = User.UserId();
        var community = await communities.GetAsync(id, userId, ct);
        if (!community.IsMember)
            throw new Middleware.ApiException(403, "Join this community before posting.");

        var post = await posts.CreateAsync(request, userId, ct, id);
        return CreatedAtAction(nameof(PostsController.Get), "Posts", new { id = post.Id }, post);
    }
}
