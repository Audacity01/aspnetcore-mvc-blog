using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MvcBlog.Web.Data;

/// <summary>ASP.NET Core Identity tables. Roles and the first SuperAdmin are seeded by <see cref="DatabaseInitializer"/>.</summary>
public class AuthDbContext(DbContextOptions<AuthDbContext> options) : IdentityDbContext<IdentityUser>(options);
