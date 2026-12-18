using System.Text;
using Azure.Storage.Blobs;
using Blogopedia.Observability;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NotificationService.Application.Abstractions;
using NotificationService.Application.Options;
using NotificationService.Domain.Enums;

namespace NotificationService.Infrastructure.Persistence;

public sealed class AzureBlobEmailTemplateStore(
    IOptions<AzureStorageOptions> options,
    IHostEnvironment environment,
    Serilog.ILogger logger) : IEmailTemplateStore
{
    private readonly BlobContainerClient _container = new(options.Value.ConnectionString, options.Value.TemplateContainerName);

    public async Task EnsureSeededAsync(CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            await _container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
            foreach (var templateName in EmailTemplateNames.All)
            {
                var fileName = EmailTemplateNames.FileName(templateName);
                var blob = _container.GetBlobClient(fileName);
                var path = ResolveTemplatePath(templateName);
                var source = await File.ReadAllTextAsync(path, cancellationToken);
                if (await blob.ExistsAsync(cancellationToken))
                {
                    var current = await blob.DownloadContentAsync(cancellationToken);
                    if (string.Equals(current.Value.Content.ToString(), source, StringComparison.Ordinal))
                    {
                        continue;
                    }
                }

                await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(source));
                await blob.UploadAsync(stream, overwrite: true, cancellationToken);
                logger.Here().Information("Seeded notification template {TemplateName}", templateName);
            }
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<string> GetTemplateAsync(string templateName, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var blob = _container.GetBlobClient(EmailTemplateNames.FileName(templateName));
            var response = await blob.DownloadContentAsync(cancellationToken);
            return response.Value.Content.ToString();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private string ResolveTemplatePath(string templateName)
    {
        var fileName = EmailTemplateNames.FileName(templateName);
        var candidates = new[]
        {
            Path.Combine(environment.ContentRootPath, options.Value.TemplateDirectory, fileName),
            Path.Combine(AppContext.BaseDirectory, options.Value.TemplateDirectory, fileName)
        };

        return candidates.FirstOrDefault(File.Exists)
            ?? throw new FileNotFoundException($"Notification template {fileName} was not found.");
    }
}
