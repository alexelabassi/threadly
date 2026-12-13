using System.Net;
using System.Net.Http.Json;
using Threadly.Api.DTOs.Comments;
using Threadly.Api.DTOs.Moderation;
using Threadly.Api.DTOs.Posts;
using Xunit;

namespace Threadly.Api.Tests;

public sealed partial class ApiTests
{
    [Fact]
    public async Task Comment_reporting_validates_requests_and_scopes_moderation_to_the_community()
    {
        using var owner = app.Session();
        using var reporter = app.Session();
        using var otherOwner = app.Session();
        using var visitor = app.Session();
        using var commenter = app.Session();
        await RegisterAsync(owner, "comment_report_owner");
        await RegisterAsync(reporter, "comment_report_user");
        await RegisterAsync(otherOwner, "other_comment_owner");
        await RegisterAsync(commenter, "comment_report_author");
        var community = await CreateCommunityAsync(owner, "Comment Reports");
        var otherCommunity = await CreateCommunityAsync(otherOwner, "Other Comment Reports");
        var post = await CreatePostAsync(owner, "Discussion", community.Id);
        using var joined = await SendAsync(commenter, HttpMethod.Post, $"/api/communities/{community.Id}/membership");
        Assert.Equal(HttpStatusCode.OK, joined.StatusCode);
        var comment = await CreateCommentAsync(commenter, post.Id, "Comment to review");
        var general = await CreatePostAsync(owner);
        var generalComment = await CreateCommentAsync(owner, general.Id);
        var reportPath = $"{CommentsPath(post.Id)}/{comment.Id}/reports";
        var queue = $"/api/communities/{community.Id}/moderation/comment-reports";
        var otherQueue = $"/api/communities/{otherCommunity.Id}/moderation/comment-reports";
        var remove = $"/api/communities/{community.Id}/moderation/comments/{comment.Id}";
        var otherRemove = $"/api/communities/{otherCommunity.Id}/moderation/comments/{comment.Id}";
        var reason = new { reason = " Please review. " };

        using var anonymous = await SendAsync(visitor, HttpMethod.Post, reportPath, reason);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        using var noCsrf = await SendAsync(reporter, HttpMethod.Post, reportPath, reason, csrf: false);
        Assert.Equal(HttpStatusCode.BadRequest, noCsrf.StatusCode);
        using var blank = await SendAsync(reporter, HttpMethod.Post, reportPath, new { reason = " " });
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
        using var tooLong = await SendAsync(reporter, HttpMethod.Post, reportPath, new { reason = new string('x', 501) });
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        using var self = await SendAsync(commenter, HttpMethod.Post, reportPath, reason);
        Assert.Equal(HttpStatusCode.BadRequest, self.StatusCode);
        using var wrongPost = await SendAsync(reporter, HttpMethod.Post, $"{CommentsPath(general.Id)}/{comment.Id}/reports", reason);
        Assert.Equal(HttpStatusCode.NotFound, wrongPost.StatusCode);
        using var noCommunity = await SendAsync(reporter, HttpMethod.Post, $"{CommentsPath(general.Id)}/{generalComment.Id}/reports", reason);
        Assert.Equal(HttpStatusCode.BadRequest, noCommunity.StatusCode);
        using var submitted = await SendAsync(reporter, HttpMethod.Post, reportPath, reason);
        Assert.Equal(HttpStatusCode.NoContent, submitted.StatusCode);
        using var duplicate = await SendAsync(reporter, HttpMethod.Post, reportPath, reason);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        using var forbiddenQueue = await reporter.GetAsync(queue);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenQueue.StatusCode);
        using var anonymousQueue = await visitor.GetAsync(queue);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousQueue.StatusCode);
        Assert.Empty((await otherOwner.GetFromJsonAsync<PageResult<CommentReportDto>>(otherQueue))!.Items);
        var report = Assert.Single((await owner.GetFromJsonAsync<PageResult<CommentReportDto>>(queue))!.Items);
        Assert.Equal(comment.Id, report.CommentId);
        Assert.Equal(comment.Content, report.Content);
        Assert.Equal("Please review.", report.Reason);
        using var wrongDismiss = await SendAsync(otherOwner, HttpMethod.Post, $"{otherQueue}/{report.Id}/dismiss");
        Assert.Equal(HttpStatusCode.NotFound, wrongDismiss.StatusCode);
        using var forbiddenDismiss = await SendAsync(reporter, HttpMethod.Post, $"{queue}/{report.Id}/dismiss");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenDismiss.StatusCode);
        using var forbiddenRemove = await SendAsync(reporter, HttpMethod.Delete, remove);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenRemove.StatusCode);
        using var wrongRemove = await SendAsync(otherOwner, HttpMethod.Delete, otherRemove);
        Assert.Equal(HttpStatusCode.NotFound, wrongRemove.StatusCode);
        using var dismissed = await SendAsync(owner, HttpMethod.Post, $"{queue}/{report.Id}/dismiss");
        Assert.Equal(HttpStatusCode.NoContent, dismissed.StatusCode);
        Assert.Empty((await owner.GetFromJsonAsync<PageResult<CommentReportDto>>(queue))!.Items);
        using var kept = await visitor.GetAsync($"{CommentsPath(post.Id)}/{comment.Id}");
        Assert.Equal(HttpStatusCode.OK, kept.StatusCode);
        using var resubmitted = await SendAsync(reporter, HttpMethod.Post, reportPath, reason);
        using var second = await SendAsync(otherOwner, HttpMethod.Post, reportPath, reason);
        Assert.Equal(HttpStatusCode.NoContent, resubmitted.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Equal(2, (await owner.GetFromJsonAsync<PageResult<CommentReportDto>>(queue))!.TotalCount);
        using var removed = await SendAsync(owner, HttpMethod.Delete, remove);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Empty((await owner.GetFromJsonAsync<PageResult<CommentReportDto>>(queue))!.Items);
        using var missing = await visitor.GetAsync($"{CommentsPath(post.Id)}/{comment.Id}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Empty((await visitor.GetFromJsonAsync<PageResult<CommentDto>>(CommentsPath(post.Id)))!.Items);
        Assert.Equal(0, (await visitor.GetFromJsonAsync<PostDto>($"/api/posts/{post.Id}"))!.CommentCount);
    }
}
