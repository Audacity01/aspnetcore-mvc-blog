using Microsoft.Extensions.Options;
using MvcBlog.Web.Configuration;

namespace MvcBlog.Web.Storage;

/// <summary>Stores images as files on local disk. The default provider: no cloud account needed.</summary>
public sealed class LocalDiskImageStorage : IImageStorage
{
    private const int BufferSize = 81920;

    public LocalDiskImageStorage(IOptions<StorageOptions> options, IHostEnvironment environment)
    {
        var configured = options.Value.LocalDisk.RootPath;
        RootPath = Path.GetFullPath(Path.IsPathRooted(configured)
            ? configured
            : Path.Combine(environment.ContentRootPath, configured));
    }

    public string RootPath { get; }

    public async Task SaveAsync(string name, Stream content, ImageFormat format, CancellationToken cancellationToken = default)
    {
        var path = PathFor(name);
        Directory.CreateDirectory(RootPath);
        await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize, useAsync: true);
        await content.CopyToAsync(file, cancellationToken);
    }

    public Task<Stream?> OpenReadAsync(string name, CancellationToken cancellationToken = default)
    {
        var path = PathFor(name);
        Stream? stream = File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, useAsync: true)
            : null;
        return Task.FromResult(stream);
    }

    public Task CheckAvailabilityAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(RootPath);
        return Task.CompletedTask;
    }

    private string PathFor(string name)
    {
        if (!ImageNames.IsValid(name))
        {
            throw new ArgumentException("Not a stored image name.", nameof(name));
        }

        return Path.Combine(RootPath, name);
    }
}
