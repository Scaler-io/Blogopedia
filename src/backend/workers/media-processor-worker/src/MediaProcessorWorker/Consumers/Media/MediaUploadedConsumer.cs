using Blogopedia.Contracts.Events;
using Blogopedia.Observability;
using MassTransit;
using MediaProcessorWorker.Abstractions.Media;

namespace MediaProcessorWorker.Consumers.Media;

public sealed class MediaUploadedConsumer(
    IMediaProcessingService processor,
    Serilog.ILogger logger) : IConsumer<MediaUploaded>
{
    public async Task Consume(ConsumeContext<MediaUploaded> context)
    {
        logger.Here().MethodEntered();
        try
        {
            logger.Here().Information(
                "Consuming {EventName} {EventId} for media {MediaId}",
                nameof(MediaUploaded),
                context.Message.EventId,
                context.Message.MediaId);
            await processor.ProcessAsync(context.Message, context.CancellationToken);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
