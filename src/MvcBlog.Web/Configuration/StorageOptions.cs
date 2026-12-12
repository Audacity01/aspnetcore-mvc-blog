using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace MvcBlog.Web.Configuration;

public enum StorageProvider
{
    /// <summary>Files under <see cref="LocalDiskStorageOptions.RootPath"/>. The default; needs no account.</summary>
    LocalDisk,

    /// <summary>Azure Blob Storage: managed identity on Azure, your own sign-in or a connection string locally.</summary>
    AzureBlob,
}

/// <summary>Where uploaded images are stored (<c>Storage</c> section).</summary>
public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>Hard ceiling for <see cref="MaxUploadBytes"/>, also used as the request body limit.</summary>
    public const long UploadCeilingBytes = 10 * 1024 * 1024;

    public StorageProvider Provider { get; set; } = StorageProvider.LocalDisk;

    [Range(1, UploadCeilingBytes)]
    public long MaxUploadBytes { get; set; } = 2 * 1024 * 1024;

    // ValidateDataAnnotations checks nested sections only when they are marked with [ValidateObjectMembers].
    [ValidateObjectMembers]
    public LocalDiskStorageOptions LocalDisk { get; set; } = new();

    [ValidateObjectMembers]
    public AzureBlobStorageOptions AzureBlob { get; set; } = new();
}

public sealed class LocalDiskStorageOptions
{
    /// <summary>Directory for uploads; a relative path is resolved against the content root.</summary>
    [Required]
    public string RootPath { get; set; } = "App_Data/uploads";
}

public sealed class AzureBlobStorageOptions
{
    /// <summary>
    /// Blob service endpoint, e.g. <c>https://account.blob.core.windows.net</c>. Used with DefaultAzureCredential
    /// (managed identity on Azure, your developer sign-in locally).
    /// </summary>
    public Uri? ServiceUri { get; set; }

    /// <summary>Connection string, for a local storage emulator or a test account. Takes precedence over ServiceUri.</summary>
    public string? ConnectionString { get; set; }

    [Required]
    [RegularExpression("^[a-z0-9](?!.*--)[a-z0-9-]{1,61}[a-z0-9]$", ErrorMessage = "Not a valid blob container name.")]
    public string ContainerName { get; set; } = "images";
}
