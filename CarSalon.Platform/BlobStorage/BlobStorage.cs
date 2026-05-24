using System.Text;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Options;

namespace CarSalon.Platform.BlobStorage;

public class BlobStorage : IBlobStorage
{
    private readonly BlobContainerClient _container;

    public BlobStorage(BlobServiceClient client, IOptions<BlobOptions> options)
    {
        _container = client.GetBlobContainerClient(options.Value.ContainerName);
    }

    public async Task<bool> ExistsAsync(string blobName, CancellationToken cancellationToken = default)
    {
        var blob = _container.GetBlobClient(blobName);
        return await blob.ExistsAsync(cancellationToken);
    }

    public async Task UploadJsonAsync(string blobName, string json, bool overwrite, CancellationToken cancellationToken = default)
    {
        var blob = _container.GetBlobClient(blobName);
        var bytes = Encoding.UTF8.GetBytes(json);
        using var stream = new MemoryStream(bytes);
        await blob.UploadAsync(stream, overwrite, cancellationToken);
    }

    public async Task<string?> DownloadJsonAsync(string blobName, CancellationToken cancellationToken = default)
    {
        var blob = _container.GetBlobClient(blobName);
        if (!await blob.ExistsAsync(cancellationToken))
        {
            return null;
        }

        var response = await blob.DownloadContentAsync(cancellationToken);
        return response.Value.Content.ToString();
    }

    public async Task<bool> DeleteIfExistsAsync(string blobName, CancellationToken cancellationToken = default)
    {
        var blob = _container.GetBlobClient(blobName);
        var response = await blob.DeleteIfExistsAsync(cancellationToken: cancellationToken);
        return response.Value;
    }

    public async Task<IReadOnlyList<string>> ListByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        var names = new List<string>();
        await foreach (var item in _container.GetBlobsAsync(prefix: prefix, cancellationToken: cancellationToken))
        {
            names.Add(item.Name);
        }
        return names;
    }
}
