using MvcBlog.Web.Storage;

namespace MvcBlog.Web.Tests.Storage;

public class ImageNamesTests
{
    [Fact]
    public void New_names_are_valid_and_unique()
    {
        var first = ImageNames.New(ImageFormat.WebP);
        var second = ImageNames.New(ImageFormat.WebP);

        ImageNames.IsValid(first).ShouldBeTrue();
        first.ShouldEndWith(".webp");
        first.ShouldNotBe(second);
        ImageNames.ToUrl(first).ShouldBe($"/media/{first}");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("../appsettings.json")]
    [InlineData("..%2fappsettings.json")]
    [InlineData("0123456789abcdef0123456789abcdef.svg")]
    [InlineData("0123456789ABCDEF0123456789ABCDEF.png")]
    [InlineData("0123456789abcdef0123456789abcdef.png/../x.png")]
    [InlineData("photo.png")]
    public void Names_the_app_did_not_generate_are_rejected(string? name)
    {
        ImageNames.IsValid(name).ShouldBeFalse();
    }
}
