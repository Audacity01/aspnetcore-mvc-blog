using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MvcBlog.Web.Configuration;
using MvcBlog.Web.Storage;

namespace MvcBlog.Web.Tests.Storage;

public sealed class LocalDiskImageStorageTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "mvcblog-unit", Guid.NewGuid().ToString("N"));
    private readonly LocalDiskImageStorage _storage;

    public LocalDiskImageStorageTests()
    {
        var options = Options.Create(new StorageOptions { LocalDisk = new LocalDiskStorageOptions { RootPath = _root } });
        _storage = new LocalDiskImageStorage(options, new FakeEnvironment());
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Saved_images_can_be_read_back()
    {
        var name = ImageNames.New(ImageFormat.Png);
        byte[] content = [1, 2, 3, 4];

        await _storage.SaveAsync(name, new MemoryStream(content), ImageFormat.Png, Token);
        await using var stored = await _storage.OpenReadAsync(name, Token);

        stored.ShouldNotBeNull();
        using var copy = new MemoryStream();
        await stored.CopyToAsync(copy, Token);
        copy.ToArray().ShouldBe(content);
    }

    [Fact]
    public async Task Missing_images_return_null()
    {
        (await _storage.OpenReadAsync(ImageNames.New(ImageFormat.Jpeg), Token)).ShouldBeNull();
    }

    [Fact]
    public async Task An_existing_image_is_never_overwritten()
    {
        var name = ImageNames.New(ImageFormat.Gif);
        await _storage.SaveAsync(name, new MemoryStream([1]), ImageFormat.Gif, Token);

        await Should.ThrowAsync<IOException>(() => _storage.SaveAsync(name, new MemoryStream([2]), ImageFormat.Gif, Token));
    }

    [Theory]
    [InlineData("../outside.png")]
    [InlineData("appsettings.json")]
    public async Task Names_outside_the_pattern_are_refused(string name)
    {
        await Should.ThrowAsync<ArgumentException>(() => _storage.OpenReadAsync(name, Token));
    }

    [Fact]
    public void A_relative_root_is_resolved_against_the_content_root()
    {
        var options = Options.Create(new StorageOptions { LocalDisk = new LocalDiskStorageOptions { RootPath = "App_Data/uploads" } });
        var storage = new LocalDiskImageStorage(options, new FakeEnvironment());

        storage.RootPath.ShouldBe(Path.GetFullPath(Path.Combine(FakeEnvironment.Root, "App_Data/uploads")));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private sealed class FakeEnvironment : IHostEnvironment
    {
        public static readonly string Root = Path.Combine(Path.GetTempPath(), "mvcblog-content-root");

        public string EnvironmentName { get; set; } = "Testing";

        public string ApplicationName { get; set; } = "MvcBlog.Web";

        public string ContentRootPath { get; set; } = Root;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
