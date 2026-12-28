using MediaService.Domain.Constants.Media;
using MediaService.Domain.Enums.Media;
using MediaService.Domain.Rules.Media;

namespace MediaService.Domain.Entities.Media;

public sealed class MediaAsset
{
    public Guid Id { get; set; }

    public string OwnerId { get; set; } = string.Empty;

    public string OwnerTenant { get; set; } = string.Empty;

    public string Kind { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public string Status { get; set; } = MediaStatus.PendingUpload;

    public string OriginalBlobName { get; set; } = string.Empty;

    public string? ThumbnailBlobName { get; set; }

    public string? CoverBlobName { get; set; }

    public string? AvatarBlobName { get; set; }

    public int? Width { get; set; }

    public int? Height { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ProcessedAt { get; set; }

    public DateTimeOffset UploadExpiresAt { get; set; }

    public string? FailureReason { get; set; }

    public bool CanComplete => Status == MediaStatus.PendingUpload;

    public bool IsReady => Status == MediaStatus.Ready;

    public static MediaAsset StartUpload(
        string ownerId,
        string ownerTenant,
        string kind,
        string fileName,
        string contentType,
        long sizeBytes,
        DateTimeOffset now,
        DateTimeOffset expiresAt)
    {
        var id = Guid.NewGuid();
        return new MediaAsset
        {
            Id = id,
            OwnerId = ownerId,
            OwnerTenant = ownerTenant,
            Kind = kind,
            FileName = fileName,
            ContentType = contentType,
            SizeBytes = sizeBytes,
            Status = MediaStatus.PendingUpload,
            OriginalBlobName = MediaBlobNames.Original(id),
            CreatedAt = now,
            UploadExpiresAt = expiresAt
        };
    }

    public bool IsOwnedBy(string ownerId, string ownerTenant) =>
        string.Equals(OwnerId, ownerId, StringComparison.Ordinal)
        && string.Equals(OwnerTenant, ownerTenant, StringComparison.Ordinal);

    public bool IsUploadExpired(DateTimeOffset now) => UploadExpiresAt < now;

    public void CompleteUpload(string contentType, long sizeBytes, DateTimeOffset now)
    {
        ContentType = contentType;
        SizeBytes = sizeBytes;
        Status = MediaRules.IsPdf(contentType) ? MediaStatus.Ready : MediaStatus.Uploaded;
        ProcessedAt = IsReady ? now : null;
    }

    public void UpdateProcessing(string status, string? failureReason, int? width, int? height, DateTimeOffset now)
    {
        Status = status;
        FailureReason = failureReason;
        Width = width ?? Width;
        Height = height ?? Height;
        if (status is MediaStatus.Ready or MediaStatus.Failed)
        {
            ProcessedAt = now;
        }
    }

    public void Fail(string reason, DateTimeOffset now) =>
        UpdateProcessing(MediaStatus.Failed, reason, null, null, now);

    public string ReadableBlobName(bool thumbnail)
    {
        if (thumbnail)
        {
            return ThumbnailBlobName ?? AvatarBlobName ?? OriginalBlobName;
        }

        return Kind == MediaKind.Avatar
            ? AvatarBlobName ?? OriginalBlobName
            : CoverBlobName ?? OriginalBlobName;
    }

    public IEnumerable<string> BlobNames() =>
        new[] { OriginalBlobName, ThumbnailBlobName, CoverBlobName, AvatarBlobName }.OfType<string>();
}
