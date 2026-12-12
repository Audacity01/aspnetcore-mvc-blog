using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Options;
using MvcBlog.Web.Configuration;

namespace MvcBlog.Web.Storage;

/// <summary>
/// Stores images in a private Azure Blob container. On Azure it authenticates with the Web App's managed identity
/// through DefaultAzureCredential (no account keys); locally it can use your own sign-in or a connection string.
/// </summary>
public sealed class AzureBlobImageStorage : IImageStorage, IDisposable
{
    private readonly BlobContainerClient _container;
    private readonly SemaphoreSlim _createLock = new(1, 1);
    private volatile bool _containerReady;

    public AzureBlobImageStorage(IOptions<StorageOptions> options)
        : this(CreateContainerClient(options.Value.AzureBlob))
    {
    }

    public AzureBlobImageStorage(BlobContainerClient container) => _container = container;

    public async Task SaveAsync(string name, Stream content, ImageFormat format, CancellationToken cancellationToken = default)
    {
        await EnsureContainerAsync(cancellationToken);
        var options = new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = format.ContentType },
            // Names are unique, so an existing blob is never overwritten.
            Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All },
        };
        await _container.GetBlobClient(name).UploadAsync(content, options, cancellationToken);
    }

    public async Task<Stream?> OpenReadAsync(string name, CancellationToken cancellationToken = default)
    {
        try
        {
            var download = await _container.GetBlobClient(name).DownloadStreamingAsync(options: null, cancellationToken);
            return download.Value.Content;
        }
        catch (RequestFailedException ex) when (ex.Status == StatusCodes.Status404NotFound)
        {
            return null;
        }
    }

    public async Task CheckAvailabilityAsync(CancellationToken cancellationToken = default)
    {
        await EnsureContainerAsync(cancellationToken);
        await _container.GetPropertiesAsync(cancellationToken: cancellationToken);
    }

    public void Dispose() => _createLock.Dispose();

    private async Task EnsureContainerAsync(CancellationToken cancellationToken)
    {
        if (_containerReady)
        {
            return;
        }

        await _createLock.WaitAsync(cancellationToken);
        try
        {
            if (!_containerReady)
            {
                // Bicep creates the container on Azure; this covers emulators and fresh accounts. Access stays private.
                await _container.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken);
                _containerReady = true;
            }
        }
        finally
        {
            _createLock.Release();
        }
    }

    private static BlobContainerClient CreateContainerClient(AzureBlobStorageOptions options)
    {
        var service = !string.IsNullOrWhiteSpace(options.ConnectionString)
            ? new BlobServiceClient(options.ConnectionString)
            : new BlobServiceClient(options.ServiceUri, new DefaultAzureCredential());
        return service.GetBlobContainerClient(options.ContainerName);
    }
}
