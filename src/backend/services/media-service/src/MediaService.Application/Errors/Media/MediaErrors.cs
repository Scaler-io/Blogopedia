using Blogopedia.Contracts.Http;

namespace MediaService.Application.Errors.Media;

public static class MediaErrors
{
    public const string TypeNotAllowedCode = "media_type_not_allowed";
    public const string SizeExceededCode = "media_size_exceeded";
    public const string BlobMissingCode = "media_blob_missing";
    public const string UploadExpiredCode = "media_upload_expired";
    public const string NotReadyCode = "media_not_ready";

    public static ApiError NotFound(string mediaId) =>
        ApiError.NotFound($"Media {mediaId} was not found.");

    public static ApiError Forbidden() => ApiError.Forbidden();

    public static ApiError Unauthorized() => ApiError.Unauthorized();

    public static ApiError TypeNotAllowed() =>
        ApiError.Validation("The file type is not allowed for this media kind.", TypeNotAllowedCode);

    public static ApiError SizeExceeded() =>
        ApiError.Validation("The file is larger than the allowed size for this media kind.", SizeExceededCode);

    public static ApiError BlobMissing() =>
        ApiError.Conflict("The uploaded blob was not found.", BlobMissingCode);

    public static ApiError UploadExpired() =>
        ApiError.Conflict("The upload window has expired.", UploadExpiredCode);

    public static ApiError AlreadyCompleted() =>
        ApiError.Conflict("This media upload is already completed.");

    public static ApiError NotReady() =>
        ApiError.Conflict("The media file is not ready.", NotReadyCode);
}
