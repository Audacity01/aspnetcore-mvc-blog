using Microsoft.AspNetCore.Authorization;

namespace MvcBlog.Web.Authorization;

/// <summary>Authorization policies. Controllers use these names instead of role strings.</summary>
public static class Policies
{
    /// <summary>Write posts, manage tags and upload images: Admin or SuperAdmin.</summary>
    public const string ManageContent = nameof(ManageContent);

    /// <summary>Create and delete accounts: SuperAdmin only.</summary>
    public const string ManageUsers = nameof(ManageUsers);

    public static AuthorizationBuilder AddBlogPolicies(this AuthorizationBuilder builder) => builder
        .AddPolicy(ManageContent, policy => policy.RequireRole(RoleNames.Admin, RoleNames.SuperAdmin))
        .AddPolicy(ManageUsers, policy => policy.RequireRole(RoleNames.SuperAdmin));
}
