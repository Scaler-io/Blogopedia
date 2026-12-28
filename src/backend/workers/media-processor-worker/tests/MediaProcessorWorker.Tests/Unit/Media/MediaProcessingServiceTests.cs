using Blogopedia.Contracts.Events;
using MediaProcessorWorker.Imaging.Media;
using MediaProcessorWorker.Options;
using MediaProcessorWorker.Services.Media;
using MediaProcessorWorker.Tests.Fixtures.Fakes;
using Serilog;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace MediaProcessorWorker.Tests.Unit.Media;

[Trait("Category", "Unit")]
public sealed class MediaProcessingServiceTests
{
    [Fact]
    public async Task ProcessCoverWritesReady()
    {
        var client = new FakeMediaServiceClient { Original = Jpeg() };
        var service = Create(client);

        await service.ProcessAsync(Uploaded("Cover", "image/jpeg"), CancellationToken.None);

        Assert.Equal(["Processing", "Ready"], client.Updates.Select(update => update.Status));
    }

    [Fact]
    public async Task MissingOriginalMarksFailed()
    {
        var client = new FakeMediaServiceClient { OriginalMissing = true };
        var service = Create(client);

        await service.ProcessAsync(Uploaded("Cover", "image/jpeg"), CancellationToken.None);

        Assert.Contains(client.Updates, update => update.Status == "Failed");
    }

    [Fact]
    public async Task UndecodableImageMarksFailed()
    {
        var client = new FakeMediaServiceClient { Original = "not-an-image"u8.ToArray() };
        var service = Create(client);

        await service.ProcessAsync(Uploaded("Avatar", "image/jpeg"), CancellationToken.None);

        Assert.Contains(client.Updates, update => update.Status == "Failed");
    }

    [Fact]
    public async Task DerivativeWriteFailureMarksFailed()
    {
        var client = new FakeMediaServiceClient { Original = Jpeg(), StoreFails = true };
        var service = Create(client);

        await service.ProcessAsync(Uploaded("Cover", "image/jpeg"), CancellationToken.None);

        Assert.Contains(client.Updates, update => update.Status == "Failed");
    }

    [Fact]
    public async Task ProcessingPatchFailureMarksFailed()
    {
        var client = new FakeMediaServiceClient { Original = Jpeg(), PatchReadyFails = true };
        var service = Create(client);

        await service.ProcessAsync(Uploaded("Cover", "image/jpeg"), CancellationToken.None);

        Assert.Contains(client.Updates, update => update.Status == "Failed");
    }

    [Fact]
    public async Task PdfUploadIsSkipped()
    {
        var client = new FakeMediaServiceClient();
        var service = Create(client);

        await service.ProcessAsync(Uploaded("Attachment", "application/pdf"), CancellationToken.None);

        Assert.Empty(client.Updates);
    }

    private static MediaProcessingService Create(FakeMediaServiceClient client) =>
        new(
            client,
            new ImageDerivativeBuilder(Microsoft.Extensions.Options.Options.Create(new MediaProcessorOptions())),
            new LoggerConfiguration().CreateLogger());

    private static MediaUploaded Uploaded(string kind, string contentType) => new()
    {
        EventId = Guid.NewGuid(),
        OccurredAt = DateTimeOffset.UtcNow,
        MediaId = Guid.NewGuid().ToString("D"),
        OwnerId = "user-1",
        OwnerTenant = "user",
        Kind = kind,
        ContentType = contentType
    };

    private static byte[] Jpeg()
    {
        using var image = new Image<Rgba32>(32, 24);
        using var stream = new MemoryStream();
        image.SaveAsJpeg(stream);
        return stream.ToArray();
    }
}
