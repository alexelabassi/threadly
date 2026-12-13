using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Threadly.Api.DTOs.Comments;
using Threadly.Api.DTOs.Moderation;
using Threadly.Api.DTOs.Posts;
using Threadly.Api.Extensions;
using Threadly.Api.Services;

namespace Threadly.Api.Controllers;

[ApiController, Route("api/posts/{postId:guid}/comments")]
public sealed class CommentsController(CommentService comments, ModerationService moderation) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PageResult<CommentDto>>> List(Guid postId, [FromQuery] PaginationQuery query, CancellationToken ct) =>
        Ok(await comments.ListAsync(postId, query, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CommentDto>> Get(Guid postId, Guid id, CancellationToken ct) =>
        Ok(await comments.GetAsync(postId, id, ct));

    [HttpPost, Authorize]
    public async Task<ActionResult<CommentDto>> Create(Guid postId, CommentRequest request, CancellationToken ct)
    {
        var comment = await comments.CreateAsync(postId, request, User.UserId(), ct);
        return CreatedAtAction(nameof(Get), new { postId, id = comment.Id }, comment);
    }

    [HttpPut("{id:guid}"), Authorize]
    public async Task<ActionResult<CommentDto>> Update(Guid postId, Guid id, CommentRequest request, CancellationToken ct) =>
        Ok(await comments.UpdateAsync(postId, id, request, User.UserId(), ct));

    [HttpPost("{id:guid}/reports"), Authorize]
    public async Task<IActionResult> Report(Guid postId, Guid id, ReportCommentRequest request, CancellationToken ct)
    {
        await moderation.ReportCommentAsync(postId, id, User.UserId(), request, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}"), Authorize]
    public async Task<IActionResult> Delete(Guid postId, Guid id, CancellationToken ct)
    {
        await comments.DeleteAsync(postId, id, User.UserId(), ct);
        return NoContent();
    }
}
