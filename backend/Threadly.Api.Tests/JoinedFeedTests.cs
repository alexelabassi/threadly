using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Threadly.Api.Data;
using Threadly.Api.DTOs.Communities;
using Threadly.Api.DTOs.Posts;
using Threadly.Api.Models;
using Xunit;

namespace Threadly.Api.Tests;

public sealed partial class ApiTests
{
    [Fact]
    public async Task Joined_feed_requires_authentication_and_filters_before_pagination()
    {
        using var owner = app.Session();
        using var member = app.Session();
        using var visitor = app.Session();
        var ownerUser = await RegisterAsync(owner, "joined_feed_owner");
        var memberUser = await RegisterAsync(member, "joined_feed_member");
        using var first = await SendAsync(owner, HttpMethod.Post, "/api/communities",
            new { name = "Joined Community", description = "A community to join." });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var joined = (await first.Content.ReadFromJsonAsync<CommunityDto>())!;
        using var second = await SendAsync(owner, HttpMethod.Post, "/api/communities",
            new { name = "Other Community", description = "A different community." });
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        var other = (await second.Content.ReadFromJsonAsync<CommunityDto>())!;
        var earlier = await CreatePostAsync(owner, "Earlier joined post", joined.Id);
        var later = await CreatePostAsync(owner, "Later joined post", joined.Id);
        await CreatePostAsync(owner, "Other community post", other.Id);
        await CreatePostAsync(owner, "General post");

        // Neither hidden communities nor removed posts may leak into the joined feed.
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var hidden = new Community
            {
                Name = "Hidden Community",
                NormalizedName = "HIDDEN COMMUNITY",
                Description = "Not public.",
                OwnerId = ownerUser.Id,
                IsPublic = false
            };
            db.Communities.Add(hidden);
            db.CommunityMembers.Add(new CommunityMember { CommunityId = hidden.Id, UserId = memberUser.Id });
            db.Posts.AddRange(
                new Post { Title = "Hidden", Content = "Hidden content", AuthorId = ownerUser.Id, CommunityId = hidden.Id },
                new Post
                {
                    Title = "Removed",
                    Content = "Removed content",
                    AuthorId = ownerUser.Id,
                    CommunityId = joined.Id,
                    RemovedAt = DateTime.UtcNow,
                    RemovedById = ownerUser.Id
                });
            await db.SaveChangesAsync();
        }

        using var anonymous = await visitor.GetAsync("/api/posts/joined");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        var empty = (await member.GetFromJsonAsync<PageResult<PostDto>>("/api/posts/joined"))!;
        Assert.Empty(empty.Items);
        Assert.Equal(0, empty.TotalCount);

        var membership = $"/api/communities/{joined.Id}/membership";
        using var join = await SendAsync(member, HttpMethod.Post, membership);
        Assert.Equal(HttpStatusCode.OK, join.StatusCode);
        var page = (await member.GetFromJsonAsync<PageResult<PostDto>>("/api/posts/joined?page=1&pageSize=1"))!;
        Assert.Equal(2, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
        Assert.Equal(later.Id, Assert.Single(page.Items).Id);
        var next = (await member.GetFromJsonAsync<PageResult<PostDto>>("/api/posts/joined?page=2&pageSize=1"))!;
        Assert.Equal(earlier.Id, Assert.Single(next.Items).Id);
        var all = (await visitor.GetFromJsonAsync<PageResult<PostDto>>("/api/posts"))!;
        Assert.Equal(4, all.TotalCount);
        var ownerFeed = (await owner.GetFromJsonAsync<PageResult<PostDto>>("/api/posts/joined"))!;
        Assert.Equal(3, ownerFeed.TotalCount);

        using var leave = await SendAsync(member, HttpMethod.Delete, membership);
        Assert.Equal(HttpStatusCode.OK, leave.StatusCode);
        var afterLeaving = (await member.GetFromJsonAsync<PageResult<PostDto>>("/api/posts/joined"))!;
        Assert.Empty(afterLeaving.Items);
    }
}
