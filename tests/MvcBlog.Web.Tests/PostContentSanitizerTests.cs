using MvcBlog.Web.Services;

namespace MvcBlog.Web.Tests;

public class PostContentSanitizerTests
{
    private readonly PostContentSanitizer _sanitizer = new();

    [Theory]
    [InlineData("<p>Hi</p><script>alert(1)</script>", "<p>Hi</p>")]
    [InlineData("<img src=\"/media/a.png\" onerror=\"alert(1)\">", "<img src=\"/media/a.png\">")]
    [InlineData("<a href=\"javascript:alert(1)\">x</a>", "<a>x</a>")]
    [InlineData("<iframe src=\"https://evil.example\"></iframe><p>ok</p>", "<p>ok</p>")]
    [InlineData("<p style=\"position:fixed\">x</p>", "<p>x</p>")]
    [InlineData("<svg><circle onload=\"alert(1)\"/></svg>", "")]
    public void Removes_script_and_dangerous_markup(string input, string expected)
    {
        _sanitizer.Sanitize(input).ShouldBe(expected);
    }

    [Fact]
    public void Keeps_the_formatting_the_editor_produces()
    {
        const string Html = "<h2>Title</h2><p><strong>bold</strong> <em>it</em> <u>u</u> <s>s</s></p>" +
            "<ul><li>one</li></ul><ol><li>two</li></ol><blockquote>q</blockquote>" +
            "<pre>code</pre><p><a href=\"https://example.com\">link</a></p><p><img src=\"/media/0123.png\"></p>";

        _sanitizer.Sanitize(Html).ShouldBe(Html);
    }

    [Fact]
    public void Keeps_quill_alignment_classes_and_drops_other_classes()
    {
        _sanitizer.Sanitize("<p class=\"ql-align-center evil\">x</p>").ShouldBe("<p class=\"ql-align-center\">x</p>");
    }

    [Fact]
    public void Links_that_open_a_new_tab_get_noopener()
    {
        _sanitizer.Sanitize("<a href=\"https://example.com\" target=\"_blank\">x</a>")
            .ShouldBe("<a href=\"https://example.com\" target=\"_blank\" rel=\"noopener noreferrer\">x</a>");
    }
}
