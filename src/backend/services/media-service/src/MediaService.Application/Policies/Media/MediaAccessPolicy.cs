using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Http;
using MediaService.Application.Errors.Media;
using MediaService.Application.Models.Media;
using MediaService.Domain.Entities.Media;
using MediaService.Domain.Enums.Media;

namespace MediaService.Application.Policies.Media;

public static class MediaAccessPolicy
{
    public static ApiError? CheckUpload(string kind, MediaAccessContext access)
    {
        if (!access.IsAuthenticated)
        {
            return MediaErrors.Unauthorized();
        }

        if (kind == MediaKind.Avatar)
        {
            return access.CanUploadOwn || access.CanManage ? null : MediaErrors.Forbidden();
        }

        if (access.Tenant == Tenants.Admin)
        {
            return access.CanManage ? null : MediaErrors.Forbidden();
        }

        return access.CanUploadOwn && access.CanCreatePosts ? null : MediaErrors.Forbidden();
    }

    public static bool CanMutate(MediaAsset asset, MediaAccessContext access) =>
        access.CanManage || (access.Subject is not null && asset.IsOwnedBy(access.Subject, access.Tenant ?? string.Empty));

    public static bool CanReadMetadata(MediaAsset asset, MediaAccessContext access) =>
        CanMutate(asset, access) || (asset.Kind == MediaKind.Avatar && asset.IsReady);

    public static ApiError? CheckFile(MediaAsset asset, MediaAccessContext access, bool thumbnail)
    {
        if (asset.Kind == MediaKind.Attachment && !thumbnail && !access.IsAuthenticated)
        {
            return MediaErrors.Unauthorized();
        }

        return CanReadMetadata(asset, access) ? null : MediaErrors.Forbidden();
    }
}
