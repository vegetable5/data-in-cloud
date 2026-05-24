using System.Collections.Concurrent;
using CarSalon.Platform.BlobStorage;

namespace CarSalon.IntegrationTests.Purchase;

public class InMemoryBlobStorage : IBlobStorage
{
    private readonly ConcurrentDictionary<string, string> _store = new();

    public Task<bool> ExistsAsync(string blobName, CancellationToken cancellationToken = default)
        => Task.FromResult(_store.ContainsKey(blobName));

    public Task UploadJsonAsync(string blobName, string json, bool overwrite, CancellationToken cancellationToken = default)
    {
        if (!overwrite && _store.ContainsKey(blobName))
        {
            throw new InvalidOperationException($"Blob '{blobName}' already exists.");
        }

        _store[blobName] = json;
        return Task.CompletedTask;
    }

    public Task<string?> DownloadJsonAsync(string blobName, CancellationToken cancellationToken = default)
    {
        _store.TryGetValue(blobName, out var value);
        return Task.FromResult(value);
    }

    public Task<bool> DeleteIfExistsAsync(string blobName, CancellationToken cancellationToken = default)
        => Task.FromResult(_store.TryRemove(blobName, out _));

    public Task<IReadOnlyList<string>> ListByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<string> result = _store.Keys.Where(k => k.StartsWith(prefix)).ToList();
        return Task.FromResult(result);
    }
}
