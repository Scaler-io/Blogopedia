using MediaService.Application.Models.Media;

namespace MediaService.Application.Abstractions.Media;

public interface IMediaBlobStore
{
    Task EnsureReadyAsync(CancellationToken cancellationToken);

    Task<Uri> CreateWriteSasAsync(string blobName, string contentType, DateTimeOffset expiresAt, CancellationToken cancellationToken);

    Task<Uri> CreateReadSasAsync(string blobName, DateTimeOffset expiresAt, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(string blobName, CancellationToken cancellationToken);

    Task<MediaBlobProperties?> GetPropertiesAsync(string blobName, CancellationToken cancellationToken);

    Task<byte[]> ReadPrefixAsync(string blobName, int length, CancellationToken cancellationToken);

    Task<MediaBlobContent> OpenReadAsync(string blobName, CancellationToken cancellationToken);

    Task UploadAsync(string blobName, Stream content, string contentType, CancellationToken cancellationToken);

    Task DeleteAsync(string blobName, CancellationToken cancellationToken);
}
