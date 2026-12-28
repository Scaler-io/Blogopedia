using System.Collections.Concurrent;
using MediaService.Application.Abstractions.Media;
using MediaService.Application.Models.Media;
using MediaService.Application.Options;
using Microsoft.Extensions.Options;

namespace MediaService.Infrastructure.Storage.Media;

public sealed class InMemoryMediaBlobStore(IOptions<MediaStorageOptions> options) : IMediaBlobStore
{
    private readonly ConcurrentDictionary<string, BlobEntry> _blobs = new(StringComparer.Ordinal);

    public Task EnsureReadyAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<Uri> CreateWriteSasAsync(
        string blobName,
        string contentType,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken) =>
        Task.FromResult(BuildUri(blobName, "write", expiresAt));

    public Task<Uri> CreateReadSasAsync(string blobName, DateTimeOffset expiresAt, CancellationToken cancellationToken) =>
        Task.FromResult(BuildUri(blobName, "read", expiresAt));

    public Task<bool> ExistsAsync(string blobName, CancellationToken cancellationToken) =>
        Task.FromResult(_blobs.ContainsKey(blobName));

    public Task<MediaBlobProperties?> GetPropertiesAsync(string blobName, CancellationToken cancellationToken)
    {
        if (!_blobs.TryGetValue(blobName, out var entry))
        {
            return Task.FromResult<MediaBlobProperties?>(null);
        }

        return Task.FromResult<MediaBlobProperties?>(new MediaBlobProperties
        {
            SizeBytes = entry.Bytes.Length,
            ContentType = entry.ContentType
        });
    }

    public Task<byte[]> ReadPrefixAsync(string blobName, int length, CancellationToken cancellationToken)
    {
        var bytes = _blobs[blobName].Bytes;
        return Task.FromResult(bytes[..Math.Min(length, bytes.Length)]);
    }

    public Task<MediaBlobContent> OpenReadAsync(string blobName, CancellationToken cancellationToken)
    {
        var entry = _blobs[blobName];
        return Task.FromResult(new MediaBlobContent
        {
            Content = new MemoryStream(entry.Bytes, writable: false),
            ContentType = entry.ContentType,
            SizeBytes = entry.Bytes.Length
        });
    }

    public async Task UploadAsync(string blobName, Stream content, string contentType, CancellationToken cancellationToken)
    {
        using var memory = new MemoryStream();
        await content.CopyToAsync(memory, cancellationToken);
        _blobs[blobName] = new BlobEntry(memory.ToArray(), contentType);
    }

    public Task DeleteAsync(string blobName, CancellationToken cancellationToken)
    {
        _blobs.TryRemove(blobName, out _);
        return Task.CompletedTask;
    }

    public void Put(string blobName, byte[] bytes, string contentType) =>
        _blobs[blobName] = new BlobEntry(bytes, contentType);

    private Uri BuildUri(string blobName, string permission, DateTimeOffset expiresAt)
    {
        var root = string.IsNullOrWhiteSpace(options.Value.PublicBlobEndpoint)
            ? "http://localhost"
            : options.Value.PublicBlobEndpoint.TrimEnd('/');
        return new Uri($"{root}/{options.Value.ContainerName}/{blobName}?perm={permission}&exp={expiresAt.ToUnixTimeSeconds()}");
    }

    private sealed record BlobEntry(byte[] Bytes, string ContentType);
}
