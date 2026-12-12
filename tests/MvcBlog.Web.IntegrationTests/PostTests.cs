using System.Net;
using Microsoft.EntityFrameworkCore;
using MvcBlog.Web.Authorization;
using MvcBlog.Web.IntegrationTests.Infrastructure;
using MvcBlog.Web.Models.Domain;

namespace MvcBlog.Web.IntegrationTests;

public class PostTests(BlogAppFixture app)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static List<KeyValuePair<string, string>> PostForm(string handle, string heading, string content = "<p>Hello</p>", bool visible = true, params Guid[] tagIds)
    {
        var form = new List<KeyValuePair<string, string>>
        {
            new("Heading", heading),
            new("PageTitle", heading),
            new("Content", content),
            new("ShortDescription", "A short description"),
            new("UrlHandle", handle),
            new("PublishedDate", "2026-12-01"),
            new("Author", "Tester"),
            new("Visible", visible ? "true" : "false"),
        };
        form.AddRange(tagIds.Select(id => new KeyValuePair<string, string>("SelectedTagIds", id.ToString())));
        return form;
    }

    [Fact]
    public async Task An_admin_can_create_edit_and_delete_a_post()
    {
        var (admin, _) = await app.SignInAsync(RoleNames.User, RoleNames.Admin);
        using var _ = admin;
        var tag = new Tag { Name = $"t{Guid.NewGuid():N}"[..10], DisplayName = "Testing" };
        await app.WithDbAsync(async db => { db.Tags.Add(tag); await db.SaveChangesAsync(); });
        var handle = $"crud-{Guid.NewGuid():N}";

        using var created = await admin.PostFormAsync("/AdminBlogPosts/Add", "/AdminBlogPosts/Add", PostForm(handle, "First heading", tagIds: tag.Id));
        created.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var post = await app.QueryDbAsync(db => db.BlogPosts.Include(p => p.Tags).SingleAsync(p => p.UrlHandle == handle, Token));
        post.Tags.Select(t => t.Id).ShouldBe([tag.Id]);
        (await admin.GetStringAsync($"/blogs/{handle}", Token)).ShouldContain("First heading");

        using var edited = await admin.PostFormAsync($"/AdminBlogPosts/Edit/{post.Id}", $"/AdminBlogPosts/Edit/{post.Id}", PostForm(handle, "Second heading"));
        edited.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var page = await admin.GetStringAsync($"/blogs/{handle}", Token);
        page.ShouldContain("Second heading");
        page.ShouldNotContain("Testing");

        using var deleted = await admin.PostFormAsync($"/AdminBlogPosts/Edit/{post.Id}", $"/AdminBlogPosts/Delete/{post.Id}", []);
        deleted.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        using var gone = await admin.GetAsync($"/blogs/{handle}", Token);
        gone.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Hidden_posts_are_visible_only_to_admins()
    {
        var hidden = await app.CreatePostAsync(visible: false);
        var visible = await app.CreatePostAsync(visible: true);
        using var anonymous = app.CreateClient();

        var home = await anonymous.GetStringAsync("/", Token);
        home.ShouldContain(visible.Heading);
        home.ShouldNotContain(hidden.Heading);
        using (var response = await anonymous.GetAsync($"/blogs/{hidden.UrlHandle}", Token))
        {
            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        var (reader, _) = await app.SignInAsync(RoleNames.User);
        using (reader)
        using (var response = await reader.GetAsync($"/blogs/{hidden.UrlHandle}", Token))
        {
            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        using var admin = await app.SignInAsSuperAdminAsync();
        (await admin.GetStringAsync($"/blogs/{hidden.UrlHandle}", Token)).ShouldContain("This post is hidden");
    }

    [Fact]
    public async Task Post_content_is_sanitized_before_it_is_stored()
    {
        using var admin = await app.SignInAsSuperAdminAsync();
        var handle = $"xss-{Guid.NewGuid():N}";
        const string Dirty = "<p>Hello</p><script>alert('x')</script><img src=\"/media/0123456789abcdef0123456789abcdef.png\" onerror=\"alert(1)\">";

        using var response = await admin.PostFormAsync("/AdminBlogPosts/Add", "/AdminBlogPosts/Add", PostForm(handle, "Sanitized", Dirty));

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var stored = await app.QueryDbAsync(db => db.BlogPosts.Where(p => p.UrlHandle == handle).Select(p => p.Content).SingleAsync(Token));
        stored.ShouldBe("<p>Hello</p><img src=\"/media/0123456789abcdef0123456789abcdef.png\">");
        (await admin.GetStringAsync($"/blogs/{handle}", Token)).ShouldNotContain("alert(");
    }

    [Fact]
    public async Task Url_handles_must_be_unique()
    {
        var existing = await app.CreatePostAsync();
        using var admin = await app.SignInAsSuperAdminAsync();

        using var response = await admin.PostFormAsync("/AdminBlogPosts/Add", "/AdminBlogPosts/Add", PostForm(existing.UrlHandle, "Duplicate"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Token)).ShouldContain("Another post already uses this URL handle.");
    }

    [Fact]
    public async Task The_database_enforces_unique_url_handles()
    {
        var existing = await app.CreatePostAsync();

        await Should.ThrowAsync<DbUpdateException>(() => app.WithDbAsync(async db =>
        {
            db.BlogPosts.Add(new BlogPost
            {
                Heading = "h",
                PageTitle = "p",
                Content = "c",
                ShortDescription = "s",
                Author = "a",
                UrlHandle = existing.UrlHandle,
            });
            await db.SaveChangesAsync(Token);
        }));
    }

    [Theory]
    [InlineData("Not A Slug")]
    [InlineData("javascript:alert(1)")]
    public async Task Invalid_url_handles_are_rejected(string handle)
    {
        using var admin = await app.SignInAsSuperAdminAsync();

        using var response = await admin.PostFormAsync("/AdminBlogPosts/Add", "/AdminBlogPosts/Add", PostForm(handle, "Bad handle"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Token)).ShouldContain("Use lowercase letters, digits and single dashes");
    }

    [Fact]
    public async Task The_tag_rule_is_enforced_on_the_form()
    {
        using var admin = await app.SignInAsSuperAdminAsync();

        using var response = await admin.PostFormAsync("/AdminTags/Add", ("Name", "same"), ("DisplayName", "Same"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Token)).ShouldContain("Display name must be different from the name.");
    }

    [Fact]
    public async Task Tag_names_must_be_unique_but_a_tag_can_keep_its_own_name()
    {
        using var admin = await app.SignInAsSuperAdminAsync();
        var name = $"t{Guid.NewGuid():N}"[..12];

        using var created = await admin.PostFormAsync("/AdminTags/Add", ("Name", name), ("DisplayName", "First"));
        created.StatusCode.ShouldBe(HttpStatusCode.Redirect);

        using var duplicate = await admin.PostFormAsync("/AdminTags/Add", ("Name", name.ToUpperInvariant()), ("DisplayName", "Second"));
        duplicate.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await duplicate.Content.ReadAsStringAsync(Token)).ShouldContain("Another tag already uses this name.");

        var tag = await app.QueryDbAsync(db => db.Tags.SingleAsync(t => t.Name == name, Token));
        using var renamed = await admin.PostFormAsync($"/AdminTags/Edit/{tag.Id}", ("Name", name), ("DisplayName", "Renamed"));
        renamed.StatusCode.ShouldBe(HttpStatusCode.Redirect);
    }

    [Fact]
    public async Task The_database_enforces_unique_tag_names()
    {
        var name = $"t{Guid.NewGuid():N}"[..12];

        await Should.ThrowAsync<DbUpdateException>(() => app.WithDbAsync(async db =>
        {
            db.Tags.Add(new Tag { Name = name, DisplayName = "One" });
            db.Tags.Add(new Tag { Name = name, DisplayName = "Two" });
            await db.SaveChangesAsync(Token);
        }));
    }

    [Theory]
    [InlineData("/AdminBlogPosts/Edit/{0}")]
    [InlineData("/AdminTags/Edit/{0}")]
    public async Task Missing_items_return_404(string pathFormat)
    {
        using var admin = await app.SignInAsSuperAdminAsync();

        using var response = await admin.GetAsync(string.Format(System.Globalization.CultureInfo.InvariantCulture, pathFormat, Guid.NewGuid()), Token);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
