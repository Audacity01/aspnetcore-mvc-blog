using System.Text.RegularExpressions;

namespace MvcBlog.Web.Storage;

/// <summary>Generates and validates stored image names: 32 hex characters plus a known extension.</summary>
public static partial class ImageNames
{
    public const string UrlPrefix = "/media/";

    public static string New(ImageFormat format) => $"{Guid.NewGuid():N}{format.Extension}";

    /// <summary>True only for names this app could have generated, which rules out path traversal.</summary>
    public static bool IsValid(string? name) => name is not null && NamePattern().IsMatch(name);

    public static string ToUrl(string name) => UrlPrefix + name;

    [GeneratedRegex(@"^[0-9a-f]{32}\.(jpg|png|gif|webp)$", RegexOptions.CultureInvariant)]
    private static partial Regex NamePattern();
}
