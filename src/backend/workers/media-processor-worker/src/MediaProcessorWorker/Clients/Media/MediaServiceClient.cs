using System.Net.Http.Headers;
using System.Net.Http.Json;
using Blogopedia.Observability;
using MediaProcessorWorker.Abstractions.Media;
using MediaProcessorWorker.Models.Media;
using MediaProcessorWorker.Options;
using Microsoft.Extensions.Options;

namespace MediaProcessorWorker.Clients.Media;

public sealed class MediaServiceClient(
    HttpClient httpClient,
    IOptions<MediaProcessorOptions> options,
    Serilog.ILogger logger) : IMediaServiceClient
{
    public async Task<byte[]> GetOriginalAsync(string mediaId, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            using var response = await httpClient.GetAsync(Url(mediaId, "file"), cancellationToken);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsByteArrayAsync(cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task StoreDerivativesAsync(
        string mediaId,
        ImageDerivatives derivatives,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            using var content = new MultipartFormDataContent();
            AddFile(content, "thumbnail", derivatives.Thumbnail, derivatives.ContentType);
            AddFile(content, "cover", derivatives.Cover, derivatives.ContentType);
            AddFile(content, "avatar", derivatives.Avatar, derivatives.ContentType);
            using var response = await httpClient.PutAsync(Url(mediaId, "derivatives"), content, cancellationToken);
            response.EnsureSuccessStatusCode();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task UpdateProcessingAsync(string mediaId, ProcessingUpdate update, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            using var response = await httpClient.PatchAsJsonAsync(Url(mediaId, "processing"), update, cancellationToken);
            response.EnsureSuccessStatusCode();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private string Url(string mediaId, string action) =>
        $"{options.Value.MediaServiceBaseUrl.TrimEnd('/')}/internal/v1/media/{mediaId}/{action}";

    private static void AddFile(MultipartFormDataContent content, string name, byte[]? bytes, string contentType)
    {
        if (bytes is null)
        {
            return;
        }

        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        content.Add(file, name, name + ".jpg");
    }
}
