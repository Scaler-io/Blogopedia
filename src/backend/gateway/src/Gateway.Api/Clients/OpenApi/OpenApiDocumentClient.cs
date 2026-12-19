using System.Text;
using Blogopedia.Contracts.Http;
using Blogopedia.Observability;
using Gateway.Api.Configuration;
using Gateway.Api.Errors.Import;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using ILogger = Serilog.ILogger;

namespace Gateway.Api.Clients.OpenApi;

public sealed class OpenApiDocumentClient(
    HttpClient httpClient,
    IOptions<OpenApiImportOptions> options,
    ILogger logger) : IOpenApiDocumentClient
{
    private const string JsonFormat = "json";

    public async Task<Result<OpenApiDocument>> FetchAsync(Uri url, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            if (!IsAllowedHost(url.Host))
            {
                logger.Here().Warning("Rejected OpenAPI import from host {Host}", url.Host);
                return Result<OpenApiDocument>.Failure(ImportErrors.HostNotAllowed(url.Host));
            }

            var download = await DownloadAsync(url, cancellationToken);
            if (!download.IsSuccess)
            {
                return Result<OpenApiDocument>.Failure(download.Error);
            }

            var result = OpenApiDocument.Parse(download.Value, JsonFormat);
            if (result.Document?.Paths is null)
            {
                var reason = result.Diagnostic?.Errors.FirstOrDefault()?.Message ?? "No paths were found.";
                logger.Here().Warning("OpenAPI document at {Url} is invalid: {Reason}", url, reason);
                return Result<OpenApiDocument>.Failure(ImportErrors.DocumentInvalid(reason));
            }

            logger.Here().Information("Fetched OpenAPI document from {Url} with {PathCount} paths", url, result.Document.Paths.Count);
            return Result<OpenApiDocument>.Success(result.Document);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private bool IsAllowedHost(string host) =>
        options.Value.AllowedHosts.Contains(host, StringComparer.OrdinalIgnoreCase);

    private async Task<Result<string>> DownloadAsync(Uri url, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            using var response = await httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return Result<string>.Failure(ImportErrors.FetchFailed($"HTTP {(int)response.StatusCode}."));
            }

            var maxBytes = options.Value.MaxDocumentBytes;
            if (response.Content.Headers.ContentLength > maxBytes)
            {
                return Result<string>.Failure(ImportErrors.FetchFailed($"The document is larger than {maxBytes} bytes."));
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            int read;
            while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
            {
                if (buffer.Length + read > maxBytes)
                {
                    return Result<string>.Failure(ImportErrors.FetchFailed($"The document is larger than {maxBytes} bytes."));
                }

                buffer.Write(chunk, 0, read);
            }

            return Result<string>.Success(Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length));
        }
        catch (HttpRequestException exception)
        {
            logger.Here().Warning("OpenAPI download from {Url} failed: {Reason}", url, exception.Message);
            return Result<string>.Failure(ImportErrors.FetchFailed(exception.Message));
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.Here().Warning("OpenAPI download from {Url} timed out", url);
            return Result<string>.Failure(ImportErrors.FetchFailed("The request timed out."));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
