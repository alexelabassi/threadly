using System.Net;
using System.Net.Http.Json;
using Threadly.Api.DTOs.Communities;
using Threadly.Api.DTOs.Moderation;
using Threadly.Api.DTOs.Posts;
using Threadly.Api.DTOs.Users;
using Xunit;

namespace Threadly.Api.Tests;

public sealed partial class ApiTests
{
    [Fact]
    public async Task Reporting_requires_sign_in_and_a_reason_for_a_public_community_post()
    {
        using var owner = app.Session();
        using var reporter = app.Session();
        await RegisterAsync(owner, "reported_post_owner");
        var community = await CreateCommunityAsync(owner, "Community Reports");
        var post = await CreatePostAsync(owner, "Post to report", community.Id);
        var reportPath = $"/api/posts/{post.Id}/reports";
        var valid = new { reason = " Off-topic promotion. " };

        using var anonymous = await SendAsync(reporter, HttpMethod.Post, reportPath, valid);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        await RegisterAsync(reporter, "reporting_user");
        using var noCsrf = await SendAsync(reporter, HttpMethod.Post, reportPath, valid, csrf: false);
        Assert.Equal(HttpStatusCode.BadRequest, noCsrf.StatusCode);
        using var blank = await SendAsync(reporter, HttpMethod.Post, reportPath, new { reason = " " });
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
        using var tooLong = await SendAsync(reporter, HttpMethod.Post, reportPath, new { reason = new string('x', 501) });
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        using var missing = await SendAsync(reporter, HttpMethod.Post, $"/api/posts/{Guid.NewGuid()}/reports", valid);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        var generalPost = await CreatePostAsync(owner);
        using var general = await SendAsync(reporter, HttpMethod.Post, $"/api/posts/{generalPost.Id}/reports", valid);
        Assert.Equal(HttpStatusCode.BadRequest, general.StatusCode);

        using var submitted = await SendAsync(reporter, HttpMethod.Post, reportPath, valid);
        Assert.Equal(HttpStatusCode.NoContent, submitted.StatusCode);
        using var duplicate = await SendAsync(reporter, HttpMethod.Post, reportPath, valid);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var reports = (await owner.GetFromJsonAsync<PageResult<PostReportDto>>(ReportsPath(community.Id)))!;
        var report = Assert.Single(reports.Items);
        Assert.Equal(post.Id, report.PostId);
        Assert.Equal("Off-topic promotion.", report.Reason);
    }

    [Fact]
    public async Task Moderation_stays_in_its_community_and_removed_posts_disappear_from_public_views()
    {
        using var owner = app.Session();
        using var otherOwner = app.Session();
        using var reporter = app.Session();
        using var visitor = app.Session();
        var author = await RegisterAsync(owner, "local_mod_owner");
        await RegisterAsync(otherOwner, "other_mod_owner");
        await RegisterAsync(reporter, "queue_reporter");
        var community = await CreateCommunityAsync(owner, "Moderation Scope");
        var otherCommunity = await CreateCommunityAsync(otherOwner, "Other Scope");
        var post = await CreatePostAsync(owner, "Reported post", community.Id);
        var otherPost = await CreatePostAsync(otherOwner, "Other community post", otherCommunity.Id);
        var generalPost = await CreatePostAsync(owner, "General post");
        var reason = new { reason = "Please review this post." };
        using var reported = await SendAsync(reporter, HttpMethod.Post, $"/api/posts/{post.Id}/reports", reason);
        using var otherReported = await SendAsync(reporter, HttpMethod.Post, $"/api/posts/{otherPost.Id}/reports", reason);
        Assert.Equal(HttpStatusCode.NoContent, reported.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, otherReported.StatusCode);
        using var joined = await SendAsync(otherOwner, HttpMethod.Post, $"/api/communities/{community.Id}/membership");
        Assert.Equal(HttpStatusCode.OK, joined.StatusCode);

        using var anonymousQueue = await visitor.GetAsync(ReportsPath(community.Id));
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousQueue.StatusCode);
        using var forbiddenQueue = await otherOwner.GetAsync(ReportsPath(community.Id));
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenQueue.StatusCode);
        var reports = (await owner.GetFromJsonAsync<PageResult<PostReportDto>>(ReportsPath(community.Id)))!;
        var report = Assert.Single(reports.Items);
        Assert.Equal(post.Id, report.PostId);
        Assert.Equal(author.Id, report.PostAuthor.Id);
        var removalPath = $"/api/communities/{community.Id}/moderation/posts/{post.Id}";
        var dismissPath = $"{ReportsPath(community.Id)}/{report.Id}/dismiss";

        using var unauthorizedRemove = await SendAsync(visitor, HttpMethod.Delete, removalPath);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorizedRemove.StatusCode);
        using var forbiddenRemove = await SendAsync(otherOwner, HttpMethod.Delete, removalPath);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenRemove.StatusCode);
        using var forbiddenDismiss = await SendAsync(otherOwner, HttpMethod.Post, dismissPath);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenDismiss.StatusCode);
        using var crossCommunity = await SendAsync(otherOwner, HttpMethod.Post, $"{ReportsPath(otherCommunity.Id)}/{report.Id}/dismiss");
        Assert.Equal(HttpStatusCode.NotFound, crossCommunity.StatusCode);
        using var crossCommunityRemove = await SendAsync(otherOwner, HttpMethod.Delete, $"/api/communities/{otherCommunity.Id}/moderation/posts/{post.Id}");
        Assert.Equal(HttpStatusCode.NotFound, crossCommunityRemove.StatusCode);

        using var dismissed = await SendAsync(owner, HttpMethod.Post, dismissPath);
        Assert.Equal(HttpStatusCode.NoContent, dismissed.StatusCode);
        Assert.Empty((await owner.GetFromJsonAsync<PageResult<PostReportDto>>(ReportsPath(community.Id)))!.Items);
        using var kept = await visitor.GetAsync($"/api/posts/{post.Id}");
        Assert.Equal(HttpStatusCode.OK, kept.StatusCode);

        using var resubmitted = await SendAsync(reporter, HttpMethod.Post, $"/api/posts/{post.Id}/reports", reason);
        using var secondReporter = await SendAsync(otherOwner, HttpMethod.Post, $"/api/posts/{post.Id}/reports", reason);
        Assert.Equal(HttpStatusCode.NoContent, resubmitted.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, secondReporter.StatusCode);
        Assert.Equal(2, (await owner.GetFromJsonAsync<PageResult<PostReportDto>>(ReportsPath(community.Id)))!.TotalCount);
        using var removed = await SendAsync(owner, HttpMethod.Delete, removalPath);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);

        var otherReports = (await otherOwner.GetFromJsonAsync<PageResult<PostReportDto>>(ReportsPath(otherCommunity.Id)))!;
        Assert.Equal(otherPost.Id, Assert.Single(otherReports.Items).PostId);
        Assert.Empty((await owner.GetFromJsonAsync<PageResult<PostReportDto>>(ReportsPath(community.Id)))!.Items);
        Assert.Empty((await visitor.GetFromJsonAsync<PageResult<PostDto>>($"/api/communities/{community.Id}/posts"))!.Items);
        Assert.DoesNotContain((await visitor.GetFromJsonAsync<PageResult<PostDto>>("/api/posts"))!.Items, p => p.Id == post.Id);
        var profile = (await visitor.GetFromJsonAsync<UserDto>($"/api/users/{author.Username}"))!;
        Assert.Equal(1, profile.PostCount);
        var profilePosts = (await owner.GetFromJsonAsync<PageResult<PostDto>>($"/api/users/{author.Username}/posts"))!;
        Assert.Equal(generalPost.Id, Assert.Single(profilePosts.Items).Id);
        using var hidden = await visitor.GetAsync($"/api/posts/{post.Id}");
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
        using var hiddenReport = await SendAsync(reporter, HttpMethod.Post, $"/api/posts/{post.Id}/reports", reason);
        Assert.Equal(HttpStatusCode.NotFound, hiddenReport.StatusCode);
        using var edit = await SendAsync(owner, HttpMethod.Put, $"/api/posts/{post.Id}", new { title = "Edit", content = "Edit" });
        Assert.Equal(HttpStatusCode.NotFound, edit.StatusCode);
    }

    [Fact]
    public async Task Only_owners_can_appoint_moderators_and_leaving_revokes_delegated_access()
    {
        using var owner = app.Session();
        using var member = app.Session();
        await RegisterAsync(owner, "appointing_owner");
        var delegateUser = await RegisterAsync(member, "appointed_member");
        var community = await CreateCommunityAsync(owner, "Moderator Appointments");
        var communityPath = $"/api/communities/{community.Id}";
        var moderatorsPath = $"{communityPath}/moderation/moderators";
        var appointmentPath = $"{moderatorsPath}/{delegateUser.Username.ToUpperInvariant()}";
        Assert.True(community.CanModerate);

        using var notMember = await SendAsync(owner, HttpMethod.Put, appointmentPath);
        Assert.Equal(HttpStatusCode.NotFound, notMember.StatusCode);
        using var joined = await SendAsync(member, HttpMethod.Post, $"{communityPath}/membership");
        Assert.Equal(HttpStatusCode.OK, joined.StatusCode);
        using var selfAppointment = await SendAsync(member, HttpMethod.Put, appointmentPath);
        Assert.Equal(HttpStatusCode.Forbidden, selfAppointment.StatusCode);

        using var appointed = await SendAsync(owner, HttpMethod.Put, appointmentPath);
        Assert.Equal(HttpStatusCode.NoContent, appointed.StatusCode);
        var moderators = (await owner.GetFromJsonAsync<AuthorDto[]>(moderatorsPath))!;
        Assert.Equal(delegateUser.Id, Assert.Single(moderators).Id);
        Assert.True((await member.GetFromJsonAsync<CommunityDto>(communityPath))!.CanModerate);
        using var access = await member.GetAsync(ReportsPath(community.Id));
        Assert.Equal(HttpStatusCode.OK, access.StatusCode);
        var post = await CreatePostAsync(owner, "Unreported post", community.Id);
        using var removeUnreported = await SendAsync(member, HttpMethod.Delete, $"{communityPath}/moderation/posts/{post.Id}");
        Assert.Equal(HttpStatusCode.NoContent, removeUnreported.StatusCode);
        using var cannotManage = await SendAsync(member, HttpMethod.Delete, appointmentPath);
        Assert.Equal(HttpStatusCode.Forbidden, cannotManage.StatusCode);

        using var revoked = await SendAsync(owner, HttpMethod.Delete, appointmentPath);
        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);
        using var afterRevocation = await member.GetAsync(ReportsPath(community.Id));
        Assert.Equal(HttpStatusCode.Forbidden, afterRevocation.StatusCode);

        using var reappointed = await SendAsync(owner, HttpMethod.Put, appointmentPath);
        Assert.Equal(HttpStatusCode.NoContent, reappointed.StatusCode);
        using var left = await SendAsync(member, HttpMethod.Delete, $"{communityPath}/membership");
        Assert.Equal(HttpStatusCode.OK, left.StatusCode);
        using var rejoined = await SendAsync(member, HttpMethod.Post, $"{communityPath}/membership");
        Assert.Equal(HttpStatusCode.OK, rejoined.StatusCode);
        Assert.False((await rejoined.Content.ReadFromJsonAsync<CommunityDto>())!.CanModerate);
        using var afterLeaving = await member.GetAsync(ReportsPath(community.Id));
        Assert.Equal(HttpStatusCode.Forbidden, afterLeaving.StatusCode);
    }

    private static string ReportsPath(Guid communityId) => $"/api/communities/{communityId}/moderation/reports";

    private static async Task<CommunityDto> CreateCommunityAsync(HttpClient client, string name)
    {
        using var creation = await SendAsync(client, HttpMethod.Post, "/api/communities",
            new { name, description = "A community for testing moderation." });
        Assert.Equal(HttpStatusCode.Created, creation.StatusCode);
        return (await creation.Content.ReadFromJsonAsync<CommunityDto>())!;
    }
}
