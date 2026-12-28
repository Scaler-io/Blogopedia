using Blogopedia.Contracts.Constants;
using Blogopedia.Hosting;
using MediaService.Application.Models.Media;

namespace MediaService.Api.Factories;

internal static class MediaAccessFactory
{
    public static MediaAccessContext From(ICurrentUser user) =>
        new()
        {
            IsAuthenticated = user.IsAuthenticated,
            Subject = user.Subject,
            Tenant = user.Tenant,
            CanUploadOwn = user.HasPermission(Permissions.User.MediaUploadOwn),
            CanCreatePosts = user.HasPermission(Permissions.User.PostCreate),
            CanManage = user.HasPermission(Permissions.Admin.MediaManage)
        };
}
