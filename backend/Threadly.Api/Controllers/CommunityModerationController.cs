using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Threadly.Api.DTOs.Moderation;
using Threadly.Api.DTOs.Posts;
using Threadly.Api.Extensions;
using Threadly.Api.Services;

namespace Threadly.Api.Controllers;

[ApiController, Authorize, Route("api/communities/{communityId:guid}/moderation")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CommunityModerationController(ModerationService moderation) : ControllerBase
{
    [HttpGet("reports")]
    public async Task<ActionResult<PageResult<PostReportDto>>> ListReports(
        Guid communityId, [FromQuery] PaginationQuery query, CancellationToken ct) =>
        Ok(await moderation.ListReportsAsync(communityId, User.UserId(), query, ct));

    [HttpPost("reports/{reportId:guid}/dismiss")]
    public async Task<IActionResult> Dismiss(Guid communityId, Guid reportId, CancellationToken ct)
    {
        await moderation.DismissAsync(communityId, reportId, User.UserId(), ct);
        return NoContent();
    }

    [HttpDelete("posts/{postId:guid}")]
    public async Task<IActionResult> RemovePost(Guid communityId, Guid postId, CancellationToken ct)
    {
        await moderation.RemovePostAsync(communityId, postId, User.UserId(), ct);
        return NoContent();
    }

    [HttpGet("comment-reports")]
    public async Task<ActionResult<PageResult<CommentReportDto>>> ListCommentReports(
        Guid communityId, [FromQuery] PaginationQuery query, CancellationToken ct) =>
        Ok(await moderation.ListCommentReportsAsync(communityId, User.UserId(), query, ct));

    [HttpPost("comment-reports/{reportId:guid}/dismiss")]
    public async Task<IActionResult> DismissCommentReport(Guid communityId, Guid reportId, CancellationToken ct)
    {
        await moderation.DismissCommentReportAsync(communityId, reportId, User.UserId(), ct);
        return NoContent();
    }

    [HttpDelete("comments/{commentId:guid}")]
    public async Task<IActionResult> RemoveComment(Guid communityId, Guid commentId, CancellationToken ct)
    {
        await moderation.RemoveCommentAsync(communityId, commentId, User.UserId(), ct);
        return NoContent();
    }

    [HttpGet("moderators")]
    public async Task<ActionResult<IReadOnlyList<AuthorDto>>> ListModerators(Guid communityId, CancellationToken ct) =>
        Ok(await moderation.ListModeratorsAsync(communityId, User.UserId(), ct));

    [HttpPut("moderators/{username}")]
    public async Task<IActionResult> AddModerator(Guid communityId, string username, CancellationToken ct)
    {
        await moderation.SetModeratorAsync(communityId, username, User.UserId(), true, ct);
        return NoContent();
    }

    [HttpDelete("moderators/{username}")]
    public async Task<IActionResult> RemoveModerator(Guid communityId, string username, CancellationToken ct)
    {
        await moderation.SetModeratorAsync(communityId, username, User.UserId(), false, ct);
        return NoContent();
    }
}
