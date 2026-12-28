using MediaProcessorWorker.Models.Media;

namespace MediaProcessorWorker.Abstractions.Media;

public interface IMediaServiceClient
{
    Task<byte[]> GetOriginalAsync(string mediaId, CancellationToken cancellationToken);

    Task StoreDerivativesAsync(string mediaId, ImageDerivatives derivatives, CancellationToken cancellationToken);

    Task UpdateProcessingAsync(string mediaId, ProcessingUpdate update, CancellationToken cancellationToken);
}
