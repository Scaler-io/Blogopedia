using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Blogopedia.Observability;
using MediaService.Application.Abstractions.Media;
using MediaService.Application.Models.Media;
using MediaService.Application.Options;
using Microsoft.Extensions.Options;
using Serilog;

namespace MediaService.Infrastructure.Storage.Media;

public sealed class AzureMediaBlobStore(
    IOptions<MediaStorageOptions> options,
    ILogger logger) : IMediaBlobStore
{
    private readonly MediaStorageOptions _options = options.Value;
    private BlobContainerClient Container => new(_options.ConnectionString, _options.ContainerName);

    public async Task EnsureReadyAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var container = Container;
            await container.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken);
            var origins = _options.CorsOrigins
                .Where(origin => !string.IsNullOrWhiteSpace(origin))
                .Select(origin => origin.Trim().TrimEnd('/'))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            if (origins.Length == 0)
            {
                logger.Here().Information("No media blob CORS origins are configured");
                return;
            }

            try
            {
                var service = new BlobServiceClient(_options.ConnectionString);
                var properties = await service.GetPropertiesAsync(cancellationToken);
                properties.Value.Cors =
                [
                    new BlobCorsRule
                    {
                        AllowedOrigins = string.Join(',', origins),
                        AllowedMethods = "GET,PUT,HEAD,OPTIONS",
                        AllowedHeaders = "*",
                        ExposedHeaders = "*",
                        MaxAgeInSeconds = 3600
                    }
                ];
                await service.SetPropertiesAsync(properties.Value, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.Here().Warning(exception, "Media blob CORS could not be applied");
            }
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public Task<Uri> CreateWriteSasAsync(
        string blobName,
        string contentType,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken)
    {
        var builder = CreateSasBuilder(blobName, expiresAt);
        builder.SetPermissions(BlobSasPermissions.Create | BlobSasPermissions.Write);
        builder.ContentType = contentType;
        return Task.FromResult(PublicUri(Container.GetBlobClient(blobName).GenerateSasUri(builder)));
    }

    public Task<Uri> CreateReadSasAsync(string blobName, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        var builder = CreateSasBuilder(blobName, expiresAt);
        builder.SetPermissions(BlobSasPermissions.Read);
        return Task.FromResult(PublicUri(Container.GetBlobClient(blobName).GenerateSasUri(builder)));
    }

    public async Task<bool> ExistsAsync(string blobName, CancellationToken cancellationToken) =>
        await Container.GetBlobClient(blobName).ExistsAsync(cancellationToken);

    public async Task<MediaBlobProperties?> GetPropertiesAsync(string blobName, CancellationToken cancellationToken)
    {
        var blob = Container.GetBlobClient(blobName);
        if (!await blob.ExistsAsync(cancellationToken))
        {
            return null;
        }

        var properties = await blob.GetPropertiesAsync(cancellationToken: cancellationToken);
        return new MediaBlobProperties
        {
            SizeBytes = properties.Value.ContentLength,
            ContentType = properties.Value.ContentType
        };
    }

    public async Task<byte[]> ReadPrefixAsync(string blobName, int length, CancellationToken cancellationToken)
    {
        var blob = Container.GetBlobClient(blobName);
        var buffer = new byte[length];
        await using var stream = await blob.OpenReadAsync(cancellationToken: cancellationToken);
        var read = await stream.ReadAsync(buffer.AsMemory(0, length), cancellationToken);
        return buffer[..read];
    }

    public async Task<MediaBlobContent> OpenReadAsync(string blobName, CancellationToken cancellationToken)
    {
        var blob = Container.GetBlobClient(blobName);
        var properties = await blob.GetPropertiesAsync(cancellationToken: cancellationToken);
        var stream = await blob.OpenReadAsync(cancellationToken: cancellationToken);
        return new MediaBlobContent
        {
            Content = stream,
            ContentType = properties.Value.ContentType,
            SizeBytes = properties.Value.ContentLength
        };
    }

    public async Task UploadAsync(string blobName, Stream content, string contentType, CancellationToken cancellationToken)
    {
        var blob = Container.GetBlobClient(blobName);
        await blob.UploadAsync(
            content,
            new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = contentType } },
            cancellationToken);
    }

    public Task DeleteAsync(string blobName, CancellationToken cancellationToken) =>
        Container.GetBlobClient(blobName).DeleteIfExistsAsync(cancellationToken: cancellationToken);

    private BlobSasBuilder CreateSasBuilder(string blobName, DateTimeOffset expiresAt) =>
        new()
        {
            BlobContainerName = _options.ContainerName,
            BlobName = blobName,
            Resource = "b",
            StartsOn = DateTimeOffset.UtcNow.AddMinutes(-1),
            ExpiresOn = expiresAt
        };

    private Uri PublicUri(Uri sasUri)
    {
        if (string.IsNullOrWhiteSpace(_options.PublicBlobEndpoint))
        {
            return sasUri;
        }

        var publicRoot = new Uri(_options.PublicBlobEndpoint.TrimEnd('/') + "/");
        var serviceRoot = new BlobServiceClient(_options.ConnectionString).Uri;
        var servicePath = serviceRoot.AbsolutePath.TrimEnd('/');
        var blobPath = sasUri.AbsolutePath;
        if (servicePath.Length > 0 && blobPath.StartsWith(servicePath + "/", StringComparison.OrdinalIgnoreCase))
        {
            blobPath = blobPath[servicePath.Length..];
        }

        var builder = new UriBuilder(sasUri)
        {
            Scheme = publicRoot.Scheme,
            Host = publicRoot.Host,
            Port = publicRoot.IsDefaultPort ? -1 : publicRoot.Port,
            Path = publicRoot.AbsolutePath.TrimEnd('/') + blobPath
        };
        return builder.Uri;
    }
}
