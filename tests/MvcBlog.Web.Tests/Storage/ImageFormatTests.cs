using System.Text;
using MvcBlog.Web.Storage;

namespace MvcBlog.Web.Tests.Storage;

public class ImageFormatTests
{
    public static TheoryData<byte[], string> Signatures => new()
    {
        { [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0, 1], ".jpg" },
        { [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D], ".png" },
        { "GIF89a\0\0\0\0\0\0"u8.ToArray(), ".gif" },
        { "GIF87a\0\0\0\0\0\0"u8.ToArray(), ".gif" },
        { "RIFF\0\0\0\0WEBP"u8.ToArray(), ".webp" },
    };

    [Theory]
    [MemberData(nameof(Signatures))]
    public void Detects_supported_formats_from_their_signature(byte[] header, string extension)
    {
        ImageFormat.Detect(header)?.Extension.ShouldBe(extension);
    }

    [Theory]
    [InlineData("<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>")]
    [InlineData("<html><body>not an image</body></html>")]
    [InlineData("MZ\u0090\0executable")]
    [InlineData("RIFF\0\0\0\0WAVE")]
    [InlineData("")]
    public void Rejects_anything_else(string content)
    {
        ImageFormat.Detect(Encoding.Latin1.GetBytes(content)).ShouldBeNull();
    }

    [Fact]
    public void A_truncated_header_is_not_a_webp()
    {
        ImageFormat.Detect("RIFF\0\0\0\0WE"u8).ShouldBeNull();
    }

    [Theory]
    [InlineData("0123456789abcdef0123456789abcdef.png", "image/png")]
    [InlineData("0123456789abcdef0123456789abcdef.JPG", "image/jpeg")]
    public void Maps_a_stored_name_back_to_its_content_type(string name, string contentType)
    {
        ImageFormat.FromFileName(name)?.ContentType.ShouldBe(contentType);
    }

    [Fact]
    public void Unknown_extensions_have_no_format()
    {
        ImageFormat.FromFileName("image.svg").ShouldBeNull();
    }
}
