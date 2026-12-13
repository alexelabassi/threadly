using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Threadly.Api.Data;
using Threadly.Api.DTOs.Comments;
using Threadly.Api.DTOs.Posts;
using Xunit;

namespace Threadly.Api.Tests;

public sealed partial class ApiTests
{
    private static string CommentsPath(Guid postId) => $"/api/posts/{postId}/comments";

    private static async Task<CommentDto> CreateCommentAsync(HttpClient client, Guid postId, string content = "A useful comment.")
    {
        using var response = await SendAsync(client, HttpMethod.Post, CommentsPath(postId), new { content });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var comment = (await response.Content.ReadFromJsonAsync<CommentDto>())!;
        Assert.Equal(comment, await client.GetFromJsonAsync<CommentDto>(response.Headers.Location));
        return comment;
    }

    [Fact]
    public async Task Comments_require_authentication_valid_content_and_antiforgery()
    {
        using var author = app.Session();
        using var visitor = app.Session();
        await RegisterAsync(author, "comment_validation");
        var post = await CreatePostAsync(author);
        var path = CommentsPath(post.Id);
        using var anonymous = await SendAsync(visitor, HttpMethod.Post, path, new { content = "Hello" });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        foreach (var content in new[] { null, "", " \n\t ", new string('x', 5001) })
        {
            using var invalid = await SendAsync(author, HttpMethod.Post, path, new { content });
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        }

        var comment = await CreateCommentAsync(author, post.Id);
        foreach (var method in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete })
        {
            var target = method == HttpMethod.Post ? path : $"{path}/{comment.Id}";
            using var anonymousWrite = await SendAsync(visitor, method, target, new { content = "Changed" });
            Assert.Equal(HttpStatusCode.Unauthorized, anonymousWrite.StatusCode);
            using var noCsrf = await SendAsync(author, method, target, new { content = "Changed" }, csrf: false);
            Assert.Equal(HttpStatusCode.BadRequest, noCsrf.StatusCode);
        }

        using var blankEdit = await SendAsync(author, HttpMethod.Put, $"{path}/{comment.Id}", new { content = " " });
        Assert.Equal(HttpStatusCode.BadRequest, blankEdit.StatusCode);
        using var invalidPage = await visitor.GetAsync($"{path}?page=0&pageSize=51");
        Assert.Equal(HttpStatusCode.BadRequest, invalidPage.StatusCode);
    }

    [Fact]
    public async Task Comments_are_public_paginated_newest_first_and_update_post_counts()
    {
        using var author = app.Session();
        using var visitor = app.Session();
        var user = await RegisterAsync(author, "comment_discussion");
        var post = await CreatePostAsync(author);
        Assert.Equal(0, post.CommentCount);
        var first = await CreateCommentAsync(author, post.Id, "  First comment  ");
        var second = await CreateCommentAsync(author, post.Id, "Second comment");
        Assert.Equal("First comment", first.Content);
        Assert.Equal(user.Id, first.Author.Id);
        Assert.Equal(post.Id, first.PostId);
        Assert.Null(first.UpdatedAt);

        var page = (await visitor.GetFromJsonAsync<PageResult<CommentDto>>($"{CommentsPath(post.Id)}?pageSize=1"))!;
        Assert.Equal(2, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
        Assert.Equal(second.Id, Assert.Single(page.Items).Id);
        var next = (await visitor.GetFromJsonAsync<PageResult<CommentDto>>($"{CommentsPath(post.Id)}?page=2&pageSize=1"))!;
        Assert.Equal(first.Id, Assert.Single(next.Items).Id);
        Assert.Equal(2, (await visitor.GetFromJsonAsync<PostDto>($"/api/posts/{post.Id}"))!.CommentCount);
        var feed = (await visitor.GetFromJsonAsync<PageResult<PostDto>>("/api/posts"))!;
        Assert.Equal(2, Assert.Single(feed.Items).CommentCount);
        var profile = (await visitor.GetFromJsonAsync<PageResult<PostDto>>($"/api/users/{user.Username}/posts"))!;
        Assert.Equal(2, Assert.Single(profile.Items).CommentCount);

        using var edit = await SendAsync(author, HttpMethod.Put, $"{CommentsPath(post.Id)}/{first.Id}", new { content = "  Revised comment  " });
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        var updated = (await edit.Content.ReadFromJsonAsync<CommentDto>())!;
        Assert.Equal("Revised comment", updated.Content);
        Assert.Equal(first.CreatedAt, updated.CreatedAt);
        Assert.NotNull(updated.UpdatedAt);
        using var deletion = await SendAsync(author, HttpMethod.Delete, $"{CommentsPath(post.Id)}/{first.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);
        using var missing = await visitor.GetAsync($"{CommentsPath(post.Id)}/{first.Id}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(1, (await visitor.GetFromJsonAsync<PostDto>($"/api/posts/{post.Id}"))!.CommentCount);
    }

    [Theory]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task Only_the_comment_author_can_edit_or_delete_even_if_the_other_user_owns_the_post(string method)
    {
        using var postOwner = app.Session();
        using var commenter = app.Session();
        await RegisterAsync(postOwner, "discussion_post_owner");
        await RegisterAsync(commenter, "discussion_commenter");
        var post = await CreatePostAsync(postOwner);
        var comment = await CreateCommentAsync(commenter, post.Id);
        using var forbidden = await SendAsync(postOwner, new HttpMethod(method), $"{CommentsPath(post.Id)}/{comment.Id}", new { content = "Changed" });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal(comment, await commenter.GetFromJsonAsync<CommentDto>($"{CommentsPath(post.Id)}/{comment.Id}"));
    }

    [Fact]
    public async Task Comments_cannot_be_accessed_under_another_post_or_a_missing_post()
    {
        using var client = app.Session();
        await RegisterAsync(client, "comment_scope");
        var first = await CreatePostAsync(client);
        var second = await CreatePostAsync(client);
        var comment = await CreateCommentAsync(client, first.Id);
        foreach (var postId in new[] { second.Id, Guid.NewGuid() })
        {
            foreach (var method in new[] { HttpMethod.Get, HttpMethod.Put, HttpMethod.Delete })
            {
                using var response = await SendAsync(client, method, $"{CommentsPath(postId)}/{comment.Id}",
                    method == HttpMethod.Put ? new { content = "Changed" } : null);
                Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            }
        }
        Assert.Empty((await client.GetFromJsonAsync<PageResult<CommentDto>>(CommentsPath(second.Id)))!.Items);
        using var missingList = await client.GetAsync(CommentsPath(Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.NotFound, missingList.StatusCode);
        using var missingCreate = await SendAsync(client, HttpMethod.Post, CommentsPath(Guid.NewGuid()), new { content = "Hello" });
        Assert.Equal(HttpStatusCode.NotFound, missingCreate.StatusCode);
    }

    [Fact]
    public async Task Community_commenting_requires_membership_but_leaving_keeps_authors_in_control()
    {
        using var owner = app.Session();
        using var member = app.Session();
        using var visitor = app.Session();
        await RegisterAsync(owner, "comment_community_owner");
        await RegisterAsync(member, "comment_community_member");
        var community = await CreateCommunityAsync(owner, "Community Comments");
        var post = await CreatePostAsync(owner, "Discuss here", community.Id);
        var path = CommentsPath(post.Id);
        using var notMember = await SendAsync(member, HttpMethod.Post, path, new { content = "Hello" });
        Assert.Equal(HttpStatusCode.Forbidden, notMember.StatusCode);
        using var join = await SendAsync(member, HttpMethod.Post, $"/api/communities/{community.Id}/membership");
        Assert.Equal(HttpStatusCode.OK, join.StatusCode);
        var comment = await CreateCommentAsync(member, post.Id);
        Assert.Equal(comment.Id, Assert.Single((await visitor.GetFromJsonAsync<PageResult<CommentDto>>(path))!.Items).Id);
        var communityPosts = (await visitor.GetFromJsonAsync<PageResult<PostDto>>($"/api/communities/{community.Id}/posts"))!;
        Assert.Equal(1, Assert.Single(communityPosts.Items).CommentCount);

        using var leave = await SendAsync(member, HttpMethod.Delete, $"/api/communities/{community.Id}/membership");
        Assert.Equal(HttpStatusCode.OK, leave.StatusCode);
        using var another = await SendAsync(member, HttpMethod.Post, path, new { content = "Another" });
        Assert.Equal(HttpStatusCode.Forbidden, another.StatusCode);
        using var edit = await SendAsync(member, HttpMethod.Put, $"{path}/{comment.Id}", new { content = "My updated words" });
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        using var deletion = await SendAsync(member, HttpMethod.Delete, $"{path}/{comment.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Comments_are_unavailable_when_the_post_is_removed_or_its_community_is_private(bool privateCommunity)
    {
        using var owner = app.Session();
        using var visitor = app.Session();
        await RegisterAsync(owner, "hidden_comment_owner");
        var community = await CreateCommunityAsync(owner, "Hidden Discussion");
        var post = await CreatePostAsync(owner, "Hidden discussion", community.Id);
        var comment = await CreateCommentAsync(owner, post.Id);
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            if (privateCommunity) (await db.Communities.SingleAsync(c => c.Id == community.Id)).IsPublic = false;
            else (await db.Posts.SingleAsync(p => p.Id == post.Id)).RemovedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }

        using var list = await visitor.GetAsync(CommentsPath(post.Id));
        Assert.Equal(HttpStatusCode.NotFound, list.StatusCode);
        using var read = await visitor.GetAsync($"{CommentsPath(post.Id)}/{comment.Id}");
        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        foreach (var method in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete })
        {
            var target = method == HttpMethod.Post ? CommentsPath(post.Id) : $"{CommentsPath(post.Id)}/{comment.Id}";
            using var write = await SendAsync(owner, method, target, new { content = "Changed" });
            Assert.Equal(HttpStatusCode.NotFound, write.StatusCode);
        }
    }

    [Fact]
    public async Task Deleting_a_post_deletes_its_comments_without_affecting_other_discussions()
    {
        using var owner = app.Session();
        await RegisterAsync(owner, "cascade_comment_owner");
        var first = await CreatePostAsync(owner);
        var second = await CreatePostAsync(owner);
        await CreateCommentAsync(owner, first.Id);
        var kept = await CreateCommentAsync(owner, second.Id);
        using var deletion = await SendAsync(owner, HttpMethod.Delete, $"/api/posts/{first.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.False(await db.Comments.AnyAsync(c => c.PostId == first.Id));
        Assert.Equal(kept.Id, (await db.Comments.SingleAsync()).Id);
    }
}
