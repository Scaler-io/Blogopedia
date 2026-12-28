using Blogopedia.Contracts.Events;

namespace MediaProcessorWorker.Abstractions.Media;

public interface IMediaProcessingService
{
    Task ProcessAsync(MediaUploaded message, CancellationToken cancellationToken);
}
