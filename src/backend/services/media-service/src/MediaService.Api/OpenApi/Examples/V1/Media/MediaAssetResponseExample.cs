using Blogopedia.Hosting;
using MediaService.Api.Contracts.V1.Media;

namespace MediaService.Api.OpenApi.Examples.V1.Media;

public sealed class MediaAssetResponseExample : IOpenApiExample<MediaAssetResponse>
{
    public MediaAssetResponse GetExample() => new()
    {
        MediaId = "0f8fad5b-d9cb-469f-a165-70867728950e",
        OwnerId = "user-1",
        OwnerTenant = "user",
        Kind = "Cover",
        FileName = "cover.jpg",
        ContentType = "image/jpeg",
        SizeBytes = 240_000,
        Status = "Ready",
        OriginalUrl = "/media/0f8fad5b-d9cb-469f-a165-70867728950e/file",
        ThumbnailUrl = "/media/0f8fad5b-d9cb-469f-a165-70867728950e/thumbnail",
        CoverUrl = "/media/0f8fad5b-d9cb-469f-a165-70867728950e/file",
        Width = 1600,
        Height = 900,
        CreatedAt = DateTimeOffset.Parse("2026-12-28T00:00:00Z"),
        ProcessedAt = DateTimeOffset.Parse("2026-12-28T00:00:05Z")
    };
}
