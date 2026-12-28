using Blogopedia.Contracts.Events;
using MediaService.Application.Models.Media;
using MediaService.Domain.Entities.Media;

namespace MediaService.Application.Factories.Media;

public static class MediaEventFactory
{
    public static MediaUploaded Uploaded(MediaAsset asset) =>
        new()
        {
            EventId = Guid.NewGuid(),
            OccurredAt = DateTimeOffset.UtcNow,
            MediaId = asset.Id.ToString("D"),
            OwnerId = asset.OwnerId,
            OwnerTenant = asset.OwnerTenant,
            Kind = asset.Kind,
            ContentType = asset.ContentType
        };

    public static MediaProcessed Processed(MediaAssetModel model) =>
        new()
        {
            EventId = Guid.NewGuid(),
            OccurredAt = DateTimeOffset.UtcNow,
            MediaId = model.MediaId,
            ThumbnailUrl = model.ThumbnailUrl,
            CoverUrl = model.CoverUrl,
            Width = model.Width,
            Height = model.Height
        };

    public static MediaProcessingFailed ProcessingFailed(MediaAsset asset) =>
        new()
        {
            EventId = Guid.NewGuid(),
            OccurredAt = DateTimeOffset.UtcNow,
            MediaId = asset.Id.ToString("D"),
            Reason = asset.FailureReason ?? "Media processing failed."
        };

    public static MediaDeleted Deleted(MediaAsset asset) =>
        new()
        {
            EventId = Guid.NewGuid(),
            OccurredAt = DateTimeOffset.UtcNow,
            MediaId = asset.Id.ToString("D")
        };
}
