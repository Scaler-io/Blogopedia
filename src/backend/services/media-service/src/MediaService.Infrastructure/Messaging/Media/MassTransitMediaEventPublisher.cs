using Blogopedia.Contracts.Events;
using Blogopedia.Observability;
using MassTransit;
using MediaService.Application.Abstractions.Media;
using Serilog;

namespace MediaService.Infrastructure.Messaging.Media;

public sealed class MassTransitMediaEventPublisher(IPublishEndpoint publishEndpoint, ILogger logger) : IMediaEventPublisher
{
    public async Task PublishUploadedAsync(MediaUploaded message, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await publishEndpoint.Publish(message, cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task PublishProcessedAsync(MediaProcessed message, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await publishEndpoint.Publish(message, cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task PublishProcessingFailedAsync(MediaProcessingFailed message, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await publishEndpoint.Publish(message, cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task PublishDeletedAsync(MediaDeleted message, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await publishEndpoint.Publish(message, cancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
