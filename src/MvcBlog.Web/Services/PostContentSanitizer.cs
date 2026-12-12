using Ganss.Xss;

namespace MvcBlog.Web.Services;

/// <summary>
/// Cleans post HTML before it is stored, because the post page renders it unencoded. Scripts, event handlers,
/// iframes, styles and javascript: URLs are removed; the formatting Quill produces is kept.
/// </summary>
public sealed class PostContentSanitizer
{
    private readonly HtmlSanitizer _sanitizer;

    public PostContentSanitizer()
    {
        var options = new HtmlSanitizerOptions
        {
            AllowedTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "p", "br", "h2", "h3", "h4", "strong", "b", "em", "i", "u", "s", "blockquote", "pre", "code",
                "ol", "ul", "li", "a", "img", "span",
            },
            AllowedAttributes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "href", "src", "alt", "title", "class", "rel", "target", "spellcheck", "data-language",
            },
            AllowedSchemes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "http", "https", "mailto" },
            UriAttributes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "href", "src" },
            // Quill marks alignment, indentation and code blocks with ql-* classes; nothing else is allowed.
            AllowedClasses = new HashSet<string>(StringComparer.Ordinal)
            {
                "ql-align-center", "ql-align-right", "ql-align-justify", "ql-syntax", "ql-code-block",
                "ql-indent-1", "ql-indent-2", "ql-indent-3", "ql-indent-4",
            },
        };

        _sanitizer = new HtmlSanitizer(options);
        // Links that open a new tab must not get a handle on this window.
        _sanitizer.PostProcessNode += (_, e) =>
        {
            if (e.Node is AngleSharp.Html.Dom.IHtmlAnchorElement anchor && anchor.HasAttribute("target"))
            {
                anchor.SetAttribute("rel", "noopener noreferrer");
            }
        };
    }

    public string Sanitize(string html) => _sanitizer.Sanitize(html).Trim();
}
