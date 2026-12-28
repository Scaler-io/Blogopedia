using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Http;
using MediaService.Application.Errors.Media;
using MediaService.Application.Models.Media;
using MediaService.Domain.Entities.Media;
using MediaService.Domain.Enums.Media;
using MediaService.Tests.Fixtures.Data;
using MediaService.Tests.Fixtures.Factories;

namespace MediaService.Tests.Unit.Media;

[Trait("Category", "Unit")]
public sealed class MediaCatalogPermissionTests
{
    [Fact]
    public async Task ReaderCanStartAvatarOnly()
    {
        var (service, _, _, _) = CatalogServiceFactory.Create();
        var reader = Reader();

        var avatar = await service.StartUploadAsync(Avatar(), reader, CancellationToken.None);
        var cover = await service.StartUploadAsync(Cover(), reader, CancellationToken.None);

        Assert.True(avatar.IsSuccess);
        Assert.False(cover.IsSuccess);
        Assert.Equal(ErrorCodes.Forbidden, cover.Error.Code);
    }

    [Fact]
    public async Task UserWithoutUploadOwnIsForbidden()
    {
        var (service, _, _, _) = CatalogServiceFactory.Create();
        var access = new MediaAccessContext
        {
            IsAuthenticated = true,
            Subject = "user-1",
            Tenant = Tenants.User,
            CanUploadOwn = false,
            CanCreatePosts = true
        };

        var result = await service.StartUploadAsync(Avatar(), access, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.Forbidden, result.Error.Code);
    }

    [Fact]
    public async Task AnonymousStartIsUnauthorized()
    {
        var (service, _, _, _) = CatalogServiceFactory.Create();
        var result = await service.StartUploadAsync(Avatar(), new MediaAccessContext(), CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.Unauthorized, result.Error.Code);
    }

    [Fact]
    public async Task DeclaredTypeAndSizeAreRejected()
    {
        var (service, _, _, _) = CatalogServiceFactory.Create();
        var creator = Creator();

        var badType = await service.StartUploadAsync(
            new StartUploadInput
            {
                Kind = MediaKind.Cover,
                FileName = "cover.gif",
                ContentType = "image/gif",
                SizeBytes = 100,
                OwnerId = "user-1",
                OwnerTenant = Tenants.User
            },
            creator,
            CancellationToken.None);
        var tooBig = await service.StartUploadAsync(
            new StartUploadInput
            {
                Kind = MediaKind.Avatar,
                FileName = "me.jpg",
                ContentType = "image/jpeg",
                SizeBytes = MediaRulesAvatarOverflow(),
                OwnerId = "user-1",
                OwnerTenant = Tenants.User
            },
            creator,
            CancellationToken.None);
        var empty = await service.StartUploadAsync(
            new StartUploadInput
            {
                Kind = MediaKind.Avatar,
                FileName = "me.jpg",
                ContentType = "image/jpeg",
                SizeBytes = 0,
                OwnerId = "user-1",
                OwnerTenant = Tenants.User
            },
            creator,
            CancellationToken.None);

        Assert.Equal(MediaErrors.TypeNotAllowedCode, badType.Error!.Code);
        Assert.Equal(MediaErrors.SizeExceededCode, tooBig.Error!.Code);
        Assert.Equal(MediaErrors.SizeExceededCode, empty.Error!.Code);
    }

    [Fact]
    public async Task SweeperRemovesExpiredPendingUploadsOnly()
    {
        var (service, repository, blobs, _) = CatalogServiceFactory.Create();
        var pending = await service.StartUploadAsync(Avatar(), Creator(), CancellationToken.None);
        var mediaId = Guid.Parse(pending.Value.MediaId);
        var asset = (await repository.GetByIdAsync(mediaId, CancellationToken.None))!;
        blobs.Put(asset.OriginalBlobName, SampleBytes.Jpeg, "image/jpeg");
        asset.UploadExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1);
        await repository.UpdateAsync(asset, CancellationToken.None);

        var readyId = Guid.NewGuid();
        repository.Seed(new MediaService.Domain.Entities.Media.MediaAsset
        {
            Id = readyId,
            OwnerId = "user-1",
            OwnerTenant = Tenants.User,
            Kind = MediaKind.Avatar,
            FileName = "ready.jpg",
            ContentType = "image/jpeg",
            SizeBytes = 16,
            Status = MediaStatus.Ready,
            OriginalBlobName = $"original/{readyId:D}",
            CreatedAt = DateTimeOffset.UtcNow,
            UploadExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-5)
        });

        await service.SweepExpiredUploadsAsync(CancellationToken.None);

        Assert.Null(await repository.GetByIdAsync(mediaId, CancellationToken.None));
        Assert.False(await blobs.ExistsAsync(asset.OriginalBlobName, CancellationToken.None));
        Assert.NotNull(await repository.GetByIdAsync(readyId, CancellationToken.None));
    }

    [Fact]
    public async Task CompleteRejectsSniffedMismatchAndDeletesBlob()
    {
        var (service, repository, blobs, _) = CatalogServiceFactory.Create();
        var started = await service.StartUploadAsync(Cover(), Creator(), CancellationToken.None);
        var mediaId = Guid.Parse(started.Value.MediaId);
        var asset = (await repository.GetByIdAsync(mediaId, CancellationToken.None))!;
        blobs.Put(asset.OriginalBlobName, SampleBytes.Text, "image/jpeg");

        var result = await service.CompleteUploadAsync(mediaId, Creator(), CancellationToken.None);
        var stored = await repository.GetByIdAsync(mediaId, CancellationToken.None);

        Assert.Equal(MediaErrors.TypeNotAllowedCode, result.Error!.Code);
        Assert.Equal(MediaStatus.Failed, stored!.Status);
        Assert.False(await blobs.ExistsAsync(asset.OriginalBlobName, CancellationToken.None));
    }

    private static MediaAccessContext Reader() => new()
    {
        IsAuthenticated = true,
        Subject = "user-1",
        Tenant = Tenants.User,
        CanUploadOwn = true,
        CanCreatePosts = false
    };

    private static MediaAccessContext Creator() => new()
    {
        IsAuthenticated = true,
        Subject = "user-1",
        Tenant = Tenants.User,
        CanUploadOwn = true,
        CanCreatePosts = true
    };

    private static StartUploadInput Avatar() => new()
    {
        Kind = MediaKind.Avatar,
        FileName = "me.jpg",
        ContentType = "image/jpeg",
        SizeBytes = 1200,
        OwnerId = "user-1",
        OwnerTenant = Tenants.User
    };

    private static StartUploadInput Cover() => new()
    {
        Kind = MediaKind.Cover,
        FileName = "cover.jpg",
        ContentType = "image/jpeg",
        SizeBytes = 1200,
        OwnerId = "user-1",
        OwnerTenant = Tenants.User
    };

    private static long MediaRulesAvatarOverflow() => (2 * 1024 * 1024) + 1;
}
