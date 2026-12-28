namespace MediaService.Application.Models.Media;

public sealed class MediaAccessContext
{
    public bool IsAuthenticated { get; set; }

    public string? Subject { get; set; }

    public string? Tenant { get; set; }

    public bool CanUploadOwn { get; set; }

    public bool CanCreatePosts { get; set; }

    public bool CanManage { get; set; }

    public static MediaAccessContext InternalOwner(string ownerId, string ownerTenant) =>
        new()
        {
            IsAuthenticated = true,
            Subject = ownerId,
            Tenant = ownerTenant,
            CanUploadOwn = true,
            CanCreatePosts = true,
            CanManage = true
        };
}
