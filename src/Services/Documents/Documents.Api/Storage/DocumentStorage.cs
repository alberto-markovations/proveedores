using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace Documents.Api.Storage;

public interface IDocumentStorage
{
    Task UploadAsync(string blobName, Stream content, string contentType, CancellationToken ct);
    Task<Stream?> OpenReadAsync(string blobName, CancellationToken ct);
    Task DeleteAsync(string blobName, CancellationToken ct);
}

public sealed class BlobStorageOptions
{
    public const string SectionName = "BlobStorage";

    /// <summary>Connection string. For local dev use Azurite ("UseDevelopmentStorage=true").</summary>
    public string ConnectionString { get; set; } = string.Empty;
    public string ContainerName { get; set; } = "provider-documents";
}

/// <summary>Private container; files are only served through the API, which enforces provider access.</summary>
public sealed class AzureBlobDocumentStorage(BlobContainerClient container) : IDocumentStorage
{
    public async Task UploadAsync(string blobName, Stream content, string contentType, CancellationToken ct)
    {
        await container.GetBlobClient(blobName).UploadAsync(content, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType },
        }, ct);
    }

    public async Task<Stream?> OpenReadAsync(string blobName, CancellationToken ct)
    {
        var blob = container.GetBlobClient(blobName);
        if (!await blob.ExistsAsync(ct)) return null;
        return await blob.OpenReadAsync(cancellationToken: ct);
    }

    public Task DeleteAsync(string blobName, CancellationToken ct) =>
        container.GetBlobClient(blobName).DeleteIfExistsAsync(DeleteSnapshotsOption.IncludeSnapshots, cancellationToken: ct);

    public static async Task EnsureContainerAsync(IServiceProvider services)
    {
        var container = services.GetRequiredService<BlobContainerClient>();
        await container.CreateIfNotExistsAsync(PublicAccessType.None);
    }
}
