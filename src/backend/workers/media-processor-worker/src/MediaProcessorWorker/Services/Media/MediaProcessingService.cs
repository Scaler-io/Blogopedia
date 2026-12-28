using Blogopedia.Contracts.Events;
using Blogopedia.Observability;
using MediaProcessorWorker.Abstractions.Media;
using MediaProcessorWorker.Constants.Media;
using MediaProcessorWorker.Models.Media;

namespace MediaProcessorWorker.Services.Media;

public sealed class MediaProcessingService(
    IMediaServiceClient media,
    IImageDerivativeBuilder derivativeBuilder,
    Serilog.ILogger logger) : IMediaProcessingService
{
    public async Task ProcessAsync(MediaUploaded message, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            if (string.Equals(message.ContentType, MediaContentTypes.Pdf, StringComparison.OrdinalIgnoreCase))
            {
                logger.Here().Information("Skipping image derivatives for PDF media {MediaId}", message.MediaId);
                return;
            }

            await media.UpdateProcessingAsync(message.MediaId, ProcessingUpdate.Started(), cancellationToken);

            try
            {
                var original = await media.GetOriginalAsync(message.MediaId, cancellationToken);
                var derivatives = derivativeBuilder.Build(original, message.Kind);
                await media.StoreDerivativesAsync(message.MediaId, derivatives, cancellationToken);
                await media.UpdateProcessingAsync(
                    message.MediaId,
                    ProcessingUpdate.Completed(derivatives.Width, derivatives.Height),
                    cancellationToken);
                logger.Here().Information("Processed media {MediaId}", message.MediaId);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.Here().Warning(exception, "Media processing failed for {MediaId}", message.MediaId);
                await media.UpdateProcessingAsync(
                    message.MediaId,
                    ProcessingUpdate.Failed(exception.Message),
                    cancellationToken);
            }
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
