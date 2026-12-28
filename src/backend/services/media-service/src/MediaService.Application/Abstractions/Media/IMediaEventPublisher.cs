using Blogopedia.Contracts.Events;

namespace MediaService.Application.Abstractions.Media;

public interface IMediaEventPublisher
{
    Task PublishUploadedAsync(MediaUploaded message, CancellationToken cancellationToken);

    Task PublishProcessedAsync(MediaProcessed message, CancellationToken cancellationToken);

    Task PublishProcessingFailedAsync(MediaProcessingFailed message, CancellationToken cancellationToken);

    Task PublishDeletedAsync(MediaDeleted message, CancellationToken cancellationToken);
}
