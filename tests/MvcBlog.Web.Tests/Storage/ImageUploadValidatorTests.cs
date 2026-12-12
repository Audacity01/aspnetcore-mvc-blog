using MvcBlog.Web.Storage;

namespace MvcBlog.Web.Tests.Storage;

public class ImageUploadValidatorTests
{
    private static readonly byte[] PngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D];

    [Fact]
    public void Accepts_an_image_within_the_limit()
    {
        var check = ImageUploadValidator.Check(1000, PngHeader, maxBytes: 2000);

        check.IsValid.ShouldBeTrue();
        check.Format.ShouldBe(ImageFormat.Png);
        check.Error.ShouldBeNull();
    }

    [Fact]
    public void Rejects_an_empty_file()
    {
        var check = ImageUploadValidator.Check(0, [], maxBytes: 2000);

        check.IsValid.ShouldBeFalse();
        check.Error.ShouldBe("Choose an image to upload.");
    }

    [Fact]
    public void Rejects_a_file_over_the_limit_before_looking_at_its_type()
    {
        var check = ImageUploadValidator.Check(2049 * 1024, PngHeader, maxBytes: 2048 * 1024);

        check.IsValid.ShouldBeFalse();
        check.Error.ShouldBe("Images can be at most 2 MB.");
    }

    [Theory]
    [InlineData(500, "500 bytes")]
    [InlineData(64 * 1024, "64 KB")]
    [InlineData(2 * 1024 * 1024, "2 MB")]
    [InlineData(1536 * 1024, "1.5 MB")]
    public void Sizes_are_shown_in_the_largest_whole_unit(long bytes, string expected)
    {
        ImageUploadValidator.FormatSize(bytes).ShouldBe(expected);
    }

    [Fact]
    public void Rejects_a_file_that_is_not_an_image()
    {
        var check = ImageUploadValidator.Check(10, "<svg></svg>"u8, maxBytes: 2000);

        check.IsValid.ShouldBeFalse();
        check.Error.ShouldBe("Only JPEG, PNG, GIF and WebP images are accepted.");
    }

    [Fact]
    public async Task Reading_the_header_rewinds_the_stream_for_storage()
    {
        using var stream = new MemoryStream([.. PngHeader, 1, 2, 3]);

        var check = await ImageUploadValidator.CheckAsync(stream, stream.Length, maxBytes: 2000, TestContext.Current.CancellationToken);

        check.Format.ShouldBe(ImageFormat.Png);
        stream.Position.ShouldBe(0);
    }
}
