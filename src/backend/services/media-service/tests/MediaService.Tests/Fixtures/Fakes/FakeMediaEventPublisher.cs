using Blogopedia.Contracts.Events;
using MediaService.Application.Abstractions.Media;

namespace MediaService.Tests.Fixtures.Fakes;

public sealed class FakeMediaEventPublisher : IMediaEventPublisher
{
    public List<MediaUploaded> Uploaded { get; } = [];

    public List<MediaProcessed> Processed { get; } = [];

    public List<MediaProcessingFailed> Failed { get; } = [];

    public List<MediaDeleted> Deleted { get; } = [];

    public Task PublishUploadedAsync(MediaUploaded message, CancellationToken cancellationToken)
    {
        Uploaded.Add(message);
        return Task.CompletedTask;
    }

    public Task PublishProcessedAsync(MediaProcessed message, CancellationToken cancellationToken)
    {
        Processed.Add(message);
        return Task.CompletedTask;
    }

    public Task PublishProcessingFailedAsync(MediaProcessingFailed message, CancellationToken cancellationToken)
    {
        Failed.Add(message);
        return Task.CompletedTask;
    }

    public Task PublishDeletedAsync(MediaDeleted message, CancellationToken cancellationToken)
    {
        Deleted.Add(message);
        return Task.CompletedTask;
    }
}
