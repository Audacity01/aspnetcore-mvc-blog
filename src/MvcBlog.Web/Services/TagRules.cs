namespace MvcBlog.Web.Services;

/// <summary>
/// The business rule for tags, kept from the original task: the display name must differ from the name
/// (the name is the short key, the display name is what readers see).
/// </summary>
public static class TagRules
{
    public const string SameNameError = "Display name must be different from the name.";

    /// <summary>Returns an error message for the DisplayName field, or null when the tag is valid.</summary>
    public static string? Validate(string? name, string? displayName)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(displayName))
        {
            return null; // [Required] reports missing values.
        }

        return string.Equals(name.Trim(), displayName.Trim(), StringComparison.OrdinalIgnoreCase)
            ? SameNameError
            : null;
    }
}
