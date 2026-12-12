using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MvcBlog.Web.Authorization;
using MvcBlog.Web.Controllers;
using MvcBlog.Web.IntegrationTests.Infrastructure;
using MvcBlog.Web.Models.Domain;

namespace MvcBlog.Web.IntegrationTests;

public class LikeAndCommentTests(BlogAppFixture app)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static async Task<LikeState> ReadStateAsync(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<LikeState>(Token))!;
    }

    [Fact]
    public async Task A_user_likes_a_post_once_and_can_unlike_it()
    {
        var post = await app.CreatePostAsync();
        var url = $"/api/posts/{post.Id}/likes";
        var (first, _) = await app.SignInAsync(RoleNames.User);
        var (second, _) = await app.SignInAsync(RoleNames.User);
        using (first)
        using (second)
        {
            (await ReadStateAsync(await first.SendApiAsync(HttpMethod.Post, url))).ShouldBe(new LikeState(1, true));
            (await ReadStateAsync(await first.SendApiAsync(HttpMethod.Post, url))).ShouldBe(new LikeState(1, true));
            (await ReadStateAsync(await second.SendApiAsync(HttpMethod.Post, url))).ShouldBe(new LikeState(2, true));
            (await ReadStateAsync(await first.SendApiAsync(HttpMethod.Delete, url))).ShouldBe(new LikeState(1, false));
            (await ReadStateAsync(await first.SendApiAsync(HttpMethod.Get, url))).ShouldBe(new LikeState(1, false));
        }
    }

    [Fact]
    public async Task The_like_is_recorded_for_the_signed_in_user_whatever_the_body_says()
    {
        var post = await app.CreatePostAsync();
        var victim = await app.CreateUserAsync(RoleNames.User);
        var (client, user) = await app.SignInAsync(RoleNames.User);
        using (client)
        {
            // The 2024 version trusted a userId in the JSON body.
            using var body = new StringContent($"{{\"blogPostId\":\"{post.Id}\",\"userId\":\"{victim.Id}\"}}", Encoding.UTF8, "application/json");
            using var response = await client.SendApiAsync(HttpMethod.Post, $"/api/posts/{post.Id}/likes", body);
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        var likers = await app.QueryDbAsync(db => db.BlogPostLikes.Where(l => l.BlogPostId == post.Id).Select(l => l.UserId).ToListAsync(Token));
        likers.ShouldBe([user.Id]);
    }

    [Fact]
    public async Task The_database_allows_one_like_per_user_and_post()
    {
        var post = await app.CreatePostAsync();
        var userId = Guid.NewGuid();

        await Should.ThrowAsync<DbUpdateException>(() => app.WithDbAsync(async db =>
        {
            db.BlogPostLikes.Add(new BlogPostLike { BlogPostId = post.Id, UserId = userId });
            db.BlogPostLikes.Add(new BlogPostLike { BlogPostId = post.Id, UserId = userId });
            await db.SaveChangesAsync(Token);
        }));
    }

    [Fact]
    public async Task Hidden_posts_cannot_be_liked()
    {
        var hidden = await app.CreatePostAsync(visible: false);
        var (client, _) = await app.SignInAsync(RoleNames.User);
        using (client)
        {
            using var response = await client.SendApiAsync(HttpMethod.Post, $"/api/posts/{hidden.Id}/likes");

            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }
    }

    [Fact]
    public async Task Readers_can_comment_and_their_name_is_shown()
    {
        var post = await app.CreatePostAsync();
        var (client, user) = await app.SignInAsync(RoleNames.User);
        using (client)
        {
            using var response = await client.PostFormAsync($"/blogs/{post.UrlHandle}", $"/blogs/{post.UrlHandle}/comments",
                [new("NewComment.Description", "Nice post <b>really</b>")]);

            response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
            var page = await client.GetStringAsync($"/blogs/{post.UrlHandle}", Token);
            page.ShouldContain(user.UserName);
            page.ShouldContain("Nice post &lt;b&gt;really&lt;/b&gt;");
        }
    }

    [Fact]
    public async Task Empty_comments_are_rejected()
    {
        var post = await app.CreatePostAsync();
        var (client, _) = await app.SignInAsync(RoleNames.User);
        using (client)
        {
            using var response = await client.PostFormAsync($"/blogs/{post.UrlHandle}", $"/blogs/{post.UrlHandle}/comments",
                [new("NewComment.Description", "   ")]);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await response.Content.ReadAsStringAsync(Token)).ShouldContain("Write a comment first.");
        }
    }

    [Fact]
    public async Task Anonymous_users_cannot_comment()
    {
        var post = await app.CreatePostAsync();
        using var client = app.CreateClient();

        // The post page has no comment form for anonymous users; the token comes from the login form.
        using var response = await client.PostFormAsync("/Account/Login", $"/blogs/{post.UrlHandle}/comments",
            [new("NewComment.Description", "Hello")]);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.LocationPath().ShouldStartWith("/Account/Login");
    }
}
