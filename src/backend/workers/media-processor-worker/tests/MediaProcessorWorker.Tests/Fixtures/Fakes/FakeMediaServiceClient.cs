using MediaProcessorWorker.Abstractions.Media;
using MediaProcessorWorker.Constants.Media;
using MediaProcessorWorker.Models.Media;

namespace MediaProcessorWorker.Tests.Fixtures.Fakes;

public sealed class FakeMediaServiceClient : IMediaServiceClient
{
    public byte[] Original { get; set; } = [];

    public bool OriginalMissing { get; set; }

    public bool StoreFails { get; set; }

    public bool PatchReadyFails { get; set; }

    public List<(string Status, string? Reason)> Updates { get; } = [];

    public Task<byte[]> GetOriginalAsync(string mediaId, CancellationToken cancellationToken)
    {
        if (OriginalMissing)
        {
            throw new HttpRequestException("Original blob was not found.");
        }

        return Task.FromResult(Original);
    }

    public Task StoreDerivativesAsync(string mediaId, ImageDerivatives derivatives, CancellationToken cancellationToken)
    {
        if (StoreFails)
        {
            throw new HttpRequestException("Derivative write failed.");
        }

        return Task.CompletedTask;
    }

    public Task UpdateProcessingAsync(string mediaId, ProcessingUpdate update, CancellationToken cancellationToken)
    {
        if (PatchReadyFails && update.Status == MediaProcessingStatus.Ready)
        {
            throw new HttpRequestException("Processing PATCH failed.");
        }

        Updates.Add((update.Status, update.FailureReason));
        return Task.CompletedTask;
    }
}
