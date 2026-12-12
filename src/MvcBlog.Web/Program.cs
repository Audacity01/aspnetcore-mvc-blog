using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MvcBlog.Web.Authorization;
using MvcBlog.Web.Configuration;
using MvcBlog.Web.Data;
using MvcBlog.Web.Observability;
using MvcBlog.Web.Repositories;
using MvcBlog.Web.Security;
using MvcBlog.Web.Services;
using MvcBlog.Web.Storage;

var builder = WebApplication.CreateBuilder(args);

// Configuration: appsettings.json holds no secrets. Locally they come from user-secrets, in containers from
// environment variables, and on Azure App Service from app settings and Key Vault references.
builder.Services.AddBlogOptions(builder.Configuration);

// Both contexts share one database. The connection string is resolved per context instance, so tests and
// hosts can supply it through any configuration source.
static void UseBlogDatabase(IServiceProvider services, DbContextOptionsBuilder options)
{
    var connectionString = services.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString;
    // Azure SQL serverless pauses when idle; retries cover the resume and other transient faults.
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure());
}

builder.Services.AddDbContext<BlogDbContext>(UseBlogDatabase);
builder.Services.AddDbContext<AuthDbContext>(UseBlogDatabase);

builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<AuthDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "mvcblog.auth";
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    // API calls get a status code instead of a redirect to the login page.
    options.Events.OnRedirectToLogin = context => RedirectOrStatus(context, StatusCodes.Status401Unauthorized);
    options.Events.OnRedirectToAccessDenied = context => RedirectOrStatus(context, StatusCodes.Status403Forbidden);

    static Task RedirectOrStatus(Microsoft.AspNetCore.Authentication.RedirectContext<CookieAuthenticationOptions> context, int status)
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = status;
        }
        else
        {
            context.Response.Redirect(context.RedirectUri);
        }

        return Task.CompletedTask;
    }
});

builder.Services.AddAuthorizationBuilder().AddBlogPolicies();

// Every unsafe request (POST, PUT, DELETE) needs an antiforgery token: forms send it as a hidden field,
// fetch() calls send it in the X-CSRF-TOKEN header.
builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    // Required fields are marked with [Required] explicitly; an empty tag list, for example, is valid.
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});
builder.Services.AddProblemDetails();

builder.Services.AddScoped<ITagRepository, TagRepository>();
builder.Services.AddScoped<IBlogPostRepository, BlogPostRepository>();
builder.Services.AddScoped<IBlogPostLikeRepository, BlogPostLikeRepository>();
builder.Services.AddScoped<IBlogPostCommentRepository, BlogPostCommentRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddSingleton<PostContentSanitizer>();
builder.Services.AddImageStorage(builder.Configuration);
builder.AddObservability();

var app = builder.Build();

app.UseExceptionHandler("/error");
app.UseStatusCodePagesWithReExecute("/error/{0}");
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseSecurityHeaders(app.Environment);
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthEndpoints();
app.MapStaticAssets();
app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

await DatabaseInitializer.InitializeAsync(app.Services);

await app.RunAsync();
