namespace CarSalon.Platform.BlobStorage;

public interface IBlobStorage
{
    Task<bool> ExistsAsync(string blobName, CancellationToken cancellationToken = default);

    Task UploadJsonAsync(string blobName, string json, bool overwrite, CancellationToken cancellationToken = default);

    Task<string?> DownloadJsonAsync(string blobName, CancellationToken cancellationToken = default);

    Task<bool> DeleteIfExistsAsync(string blobName, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> ListByPrefixAsync(string prefix, CancellationToken cancellationToken = default);
}
