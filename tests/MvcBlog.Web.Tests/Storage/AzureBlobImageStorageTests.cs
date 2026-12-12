using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using MvcBlog.Web.Storage;

namespace MvcBlog.Web.Tests.Storage;

/// <summary>
/// The Azure Blob provider against in-memory fakes of the Azure SDK clients (the SDK supports this: every client
/// has a protected constructor and virtual methods). The calls match what the app makes on Azure.
/// </summary>
public sealed class AzureBlobImageStorageTests : IDisposable
{
    private readonly FakeContainerClient _container = new();
    private readonly AzureBlobImageStorage _storage;

    public AzureBlobImageStorageTests() => _storage = new AzureBlobImageStorage(_container);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Saves_with_the_content_type_and_reads_back()
    {
        var name = ImageNames.New(ImageFormat.Png);

        await _storage.SaveAsync(name, new MemoryStream([1, 2, 3]), ImageFormat.Png, Token);
        await using var stored = await _storage.OpenReadAsync(name, Token);

        stored.ShouldNotBeNull();
        using var copy = new MemoryStream();
        await stored.CopyToAsync(copy, Token);
        copy.ToArray().ShouldBe([1, 2, 3]);
        _container.Blobs[name].ContentType.ShouldBe("image/png");
    }

    [Fact]
    public async Task Creates_the_container_once_and_keeps_it_private()
    {
        await _storage.CheckAvailabilityAsync(Token);
        await _storage.SaveAsync(ImageNames.New(ImageFormat.Gif), new MemoryStream([1]), ImageFormat.Gif, Token);

        _container.CreateCalls.ShouldBe(1);
        _container.CreatedWith.ShouldBe(PublicAccessType.None);
    }

    [Fact]
    public async Task Never_overwrites_an_existing_blob()
    {
        var name = ImageNames.New(ImageFormat.Jpeg);
        await _storage.SaveAsync(name, new MemoryStream([1]), ImageFormat.Jpeg, Token);

        var error = await Should.ThrowAsync<RequestFailedException>(
            () => _storage.SaveAsync(name, new MemoryStream([2]), ImageFormat.Jpeg, Token));

        error.Status.ShouldBe(409);
        _container.Blobs[name].Content.ShouldBe([1]);
    }

    [Fact]
    public async Task A_missing_blob_reads_as_null()
    {
        (await _storage.OpenReadAsync(ImageNames.New(ImageFormat.WebP), Token)).ShouldBeNull();
    }

    [Fact]
    public void The_provider_is_selected_from_configuration()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Storage:Provider"] = "AzureBlob",
                ["Storage:AzureBlob:ServiceUri"] = "https://example.blob.core.windows.net",
            })
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton<IHostEnvironment>(new FakeEnvironment());
        services.AddImageStorage(configuration);
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IImageStorage>().ShouldBeOfType<AzureBlobImageStorage>();
    }

    public void Dispose() => _storage.Dispose();

    private sealed class FakeContainerClient : BlobContainerClient
    {
        public Dictionary<string, (byte[] Content, string? ContentType)> Blobs { get; } = [];

        public int CreateCalls { get; private set; }

        public PublicAccessType? CreatedWith { get; private set; }

        public override Task<Response<BlobContainerInfo>> CreateIfNotExistsAsync(
            PublicAccessType publicAccessType = PublicAccessType.None,
            IDictionary<string, string>? metadata = null,
            BlobContainerEncryptionScopeOptions? encryptionScopeOptions = null,
            CancellationToken cancellationToken = default)
        {
            CreateCalls++;
            CreatedWith = publicAccessType;
            return Task.FromResult<Response<BlobContainerInfo>>(null!);
        }

        public override Task<Response<BlobContainerProperties>> GetPropertiesAsync(
            BlobRequestConditions? conditions = null,
            CancellationToken cancellationToken = default) => Task.FromResult<Response<BlobContainerProperties>>(null!);

        public override BlobClient GetBlobClient(string blobName) => new FakeBlobClient(this, blobName);
    }

    private sealed class FakeBlobClient(FakeContainerClient container, string name) : BlobClient
    {
        public override async Task<Response<BlobContentInfo>> UploadAsync(Stream content, BlobUploadOptions options, CancellationToken cancellationToken = default)
        {
            if (options.Conditions?.IfNoneMatch == ETag.All && container.Blobs.ContainsKey(name))
            {
                throw new RequestFailedException(409, "The specified blob already exists.", "BlobAlreadyExists", null);
            }

            using var copy = new MemoryStream();
            await content.CopyToAsync(copy, cancellationToken);
            container.Blobs[name] = (copy.ToArray(), options.HttpHeaders?.ContentType);
            return null!;
        }

        public override Task<Response<BlobDownloadStreamingResult>> DownloadStreamingAsync(
            BlobDownloadOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            if (!container.Blobs.TryGetValue(name, out var blob))
            {
                throw new RequestFailedException(404, "The specified blob does not exist.", "BlobNotFound", null);
            }

            var result = BlobsModelFactory.BlobDownloadStreamingResult(new MemoryStream(blob.Content));
            return Task.FromResult(Response.FromValue(result, null!));
        }
    }

    private sealed class FakeEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";

        public string ApplicationName { get; set; } = "MvcBlog.Web";

        public string ContentRootPath { get; set; } = Path.GetTempPath();

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
