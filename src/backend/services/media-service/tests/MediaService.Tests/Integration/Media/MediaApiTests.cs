using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Http;
using MediaService.Api.Contracts.V1.Media;
using MediaService.Application.Abstractions.Media;
using MediaService.Application.Errors.Media;
using MediaService.Domain.Constants.Media;
using MediaService.Domain.Enums.Media;
using MediaService.Infrastructure.Persistence;
using MediaService.Tests.Fixtures.Data;
using MediaService.Tests.Fixtures.Factories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediaService.Tests.Integration.Media;

[Trait("Category", "Integration")]
public sealed class MediaApiTests : IClassFixture<MediaApiFactory>
{
    private readonly MediaApiFactory _factory;

    public MediaApiTests(MediaApiFactory factory) => _factory = factory;

    [Fact]
    public async Task StartWithoutTokenIsUnauthorized()
    {
        using var client = _factory.CreateClient(token: null);
        var response = await client.PostAsJsonAsync("/api/v1/media/uploads", CoverBody());
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await AssertCode(response, ErrorCodes.Unauthorized);
    }

    [Fact]
    public async Task ReaderCannotStartCover()
    {
        using var client = _factory.CreateClient(MediaTestTokens.User(permissions: Permissions.User.MediaUploadOwn));
        var response = await client.PostAsJsonAsync("/api/v1/media/uploads", CoverBody());
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await AssertCode(response, ErrorCodes.Forbidden);
    }

    [Fact]
    public async Task MissingStartFieldsAreValidationFailed()
    {
        using var client = CreatorClient();
        var response = await client.PostAsJsonAsync("/api/v1/media/uploads", new { });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        await AssertCode(response, ErrorCodes.ValidationFailed);
    }

    [Fact]
    public async Task RejectedTypeAndSizeUseMediaCodes()
    {
        using var client = CreatorClient();
        var type = await client.PostAsJsonAsync("/api/v1/media/uploads", new
        {
            kind = "Cover",
            fileName = "cover.gif",
            contentType = "image/gif",
            sizeBytes = 100
        });
        var size = await client.PostAsJsonAsync("/api/v1/media/uploads", new
        {
            kind = "Avatar",
            fileName = "me.jpg",
            contentType = "image/jpeg",
            sizeBytes = 0
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, type.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, size.StatusCode);
        await AssertCode(type, MediaErrors.TypeNotAllowedCode);
        await AssertCode(size, MediaErrors.SizeExceededCode);
    }

    [Fact]
    public async Task HappyPathStartPutCompleteAndRedirect()
    {
        using var client = CreatorClient();
        var started = await StartAsync(client, CoverBody());
        PutOriginal(started.MediaId, SampleBytes.Jpeg, "image/jpeg");

        var complete = await client.PostAsync($"/api/v1/media/{started.MediaId}/complete", null);
        Assert.Equal(HttpStatusCode.OK, complete.StatusCode);
        var asset = await complete.Content.ReadFromJsonAsync<MediaAssetResponse>();
        Assert.Equal(MediaStatus.Uploaded, asset!.Status);

        await MarkReadyAsync(started.MediaId);
        var metadata = await client.GetAsync($"/api/v1/media/{started.MediaId}");
        Assert.Equal(HttpStatusCode.OK, metadata.StatusCode);

        using var anonymous = _factory.CreateClient(token: null);
        var stranger = await anonymous.GetAsync($"/api/v1/media/{started.MediaId}");
        Assert.Equal(HttpStatusCode.Forbidden, stranger.StatusCode);

        var file = await client.GetAsync($"/api/v1/media/{started.MediaId}/file");
        Assert.Equal(HttpStatusCode.Redirect, file.StatusCode);
        Assert.Contains("perm=read", file.Headers.Location?.ToString());

        var deleted = await client.DeleteAsync($"/api/v1/media/{started.MediaId}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Fact]
    public async Task CompleteFailuresCoverOwnershipMissingBlobExpirySniffAndConflict()
    {
        using var owner = CreatorClient();
        using var stranger = _factory.CreateClient(
            MediaTestTokens.User("user-2", Tenants.User, Permissions.User.MediaUploadOwn, Permissions.User.PostCreate));

        var started = await StartAsync(owner, CoverBody());
        var forbidden = await stranger.PostAsync($"/api/v1/media/{started.MediaId}/complete", null);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var missingId = await owner.PostAsync($"/api/v1/media/{Guid.NewGuid()}/complete", null);
        Assert.Equal(HttpStatusCode.NotFound, missingId.StatusCode);

        var missingBlob = await owner.PostAsync($"/api/v1/media/{started.MediaId}/complete", null);
        Assert.Equal(HttpStatusCode.Conflict, missingBlob.StatusCode);
        await AssertCode(missingBlob, MediaErrors.BlobMissingCode);

        PutOriginal(started.MediaId, SampleBytes.Text, "image/jpeg");
        var sniffed = await owner.PostAsync($"/api/v1/media/{started.MediaId}/complete", null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, sniffed.StatusCode);
        await AssertCode(sniffed, MediaErrors.TypeNotAllowedCode);

        var oversized = await StartAsync(owner, new
        {
            kind = "Avatar",
            fileName = "me.jpg",
            contentType = "image/jpeg",
            sizeBytes = 1200
        });
        PutOriginal(oversized.MediaId, SampleBytes.OversizedAvatar(), "image/jpeg");
        var tooBig = await owner.PostAsync($"/api/v1/media/{oversized.MediaId}/complete", null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, tooBig.StatusCode);
        await AssertCode(tooBig, MediaErrors.SizeExceededCode);

        var expired = await StartAsync(owner, CoverBody());
        await ExpireAsync(expired.MediaId);
        PutOriginal(expired.MediaId, SampleBytes.Jpeg, "image/jpeg");
        var expiredComplete = await owner.PostAsync($"/api/v1/media/{expired.MediaId}/complete", null);
        Assert.Equal(HttpStatusCode.Conflict, expiredComplete.StatusCode);
        await AssertCode(expiredComplete, MediaErrors.UploadExpiredCode);

        var ready = await StartAsync(owner, CoverBody());
        PutOriginal(ready.MediaId, SampleBytes.Jpeg, "image/jpeg");
        await owner.PostAsync($"/api/v1/media/{ready.MediaId}/complete", null);
        var again = await owner.PostAsync($"/api/v1/media/{ready.MediaId}/complete", null);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        await AssertCode(again, ErrorCodes.Conflict);
    }

    [Fact]
    public async Task AccessRulesCoverUnknownNotReadyAttachmentAndUnpublishedCover()
    {
        using var owner = CreatorClient();
        using var anonymous = _factory.CreateClient(token: null);
        using var reader = _factory.CreateClient(MediaTestTokens.User("reader-1", Tenants.User, Permissions.User.MediaUploadOwn));

        var unknown = await anonymous.GetAsync($"/api/v1/media/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);

        var pending = await StartAsync(owner, CoverBody());
        var notReady = await owner.GetAsync($"/api/v1/media/{pending.MediaId}/file");
        Assert.Equal(HttpStatusCode.Conflict, notReady.StatusCode);
        await AssertCode(notReady, MediaErrors.NotReadyCode);

        var cover = await StartAsync(owner, CoverBody());
        PutOriginal(cover.MediaId, SampleBytes.Jpeg, "image/jpeg");
        await owner.PostAsync($"/api/v1/media/{cover.MediaId}/complete", null);
        await MarkReadyAsync(cover.MediaId);
        var strangerCover = await anonymous.GetAsync($"/api/v1/media/{cover.MediaId}/file");
        Assert.Equal(HttpStatusCode.Forbidden, strangerCover.StatusCode);

        var attachment = await StartAsync(owner, new
        {
            kind = "Attachment",
            fileName = "notes.pdf",
            contentType = "application/pdf",
            sizeBytes = SampleBytes.Pdf.Length
        });
        PutOriginal(attachment.MediaId, SampleBytes.Pdf, "application/pdf");
        var completed = await owner.PostAsync($"/api/v1/media/{attachment.MediaId}/complete", null);
        var pdf = await completed.Content.ReadFromJsonAsync<MediaAssetResponse>();
        Assert.Equal(MediaStatus.Ready, pdf!.Status);

        var anonymousFile = await anonymous.GetAsync($"/api/v1/media/{attachment.MediaId}/file");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousFile.StatusCode);
        var readerFile = await reader.GetAsync($"/api/v1/media/{attachment.MediaId}/file");
        Assert.Equal(HttpStatusCode.Forbidden, readerFile.StatusCode);
        var ownerFile = await owner.GetAsync($"/api/v1/media/{attachment.MediaId}/file");
        Assert.Equal(HttpStatusCode.Redirect, ownerFile.StatusCode);
        using var manager = _factory.CreateClient(MediaTestTokens.Admin(Permissions.Admin.MediaManage));
        var managerFile = await manager.GetAsync($"/api/v1/media/{attachment.MediaId}/file");
        Assert.Equal(HttpStatusCode.Redirect, managerFile.StatusCode);
    }

    [Fact]
    public async Task DeleteAndAdminListEnforceOwnershipAndPermission()
    {
        using var owner = CreatorClient();
        using var stranger = _factory.CreateClient(
            MediaTestTokens.User("user-2", Tenants.User, Permissions.User.MediaUploadOwn, Permissions.User.PostCreate));
        using var manager = _factory.CreateClient(MediaTestTokens.Admin(Permissions.Admin.MediaManage));

        var started = await StartAsync(owner, CoverBody());
        var forbidden = await stranger.DeleteAsync($"/api/v1/media/{started.MediaId}");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var missing = await owner.DeleteAsync($"/api/v1/media/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        var listDenied = await owner.GetAsync("/api/v1/media/admin");
        Assert.Equal(HttpStatusCode.Forbidden, listDenied.StatusCode);
        var list = await manager.GetAsync("/api/v1/media/admin?ownerId=user-1");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
    }

    [Fact]
    public async Task InternalRoutesRejectUserTokensAndWrongClients()
    {
        using var user = CreatorClient();
        using var identity = _factory.CreateClient(MediaTestTokens.Machine(Clients.IdentityServer, Scopes.MediaInternal));
        using var processor = _factory.CreateClient(MediaTestTokens.Machine(Clients.MediaProcessor, Scopes.MediaInternal));
        using var content = _factory.CreateClient(MediaTestTokens.Machine(Clients.Content, Scopes.MediaInternal));

        var userInternal = await user.GetAsync($"/internal/v1/media/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, userInternal.StatusCode);

        var wrongAvatar = await content.PostAsJsonAsync("/internal/v1/media/avatars/uploads", new
        {
            ownerId = "user-1",
            ownerTenant = "user",
            fileName = "me.jpg",
            contentType = "image/jpeg",
            sizeBytes = 1200
        });
        Assert.Equal(HttpStatusCode.Forbidden, wrongAvatar.StatusCode);

        var started = await identity.PostAsJsonAsync("/internal/v1/media/avatars/uploads", new
        {
            ownerId = "user-1",
            ownerTenant = "user",
            fileName = "me.jpg",
            contentType = "image/jpeg",
            sizeBytes = 1200
        });
        Assert.Equal(HttpStatusCode.OK, started.StatusCode);
        var upload = await started.Content.ReadFromJsonAsync<StartUploadResponse>();

        var oversized = await identity.PostAsJsonAsync("/internal/v1/media/avatars/uploads", new
        {
            ownerId = "user-1",
            ownerTenant = "user",
            fileName = "me.jpg",
            contentType = "image/jpeg",
            sizeBytes = SampleBytes.OversizedAvatar().Length
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, oversized.StatusCode);

        var patchDenied = await identity.PatchAsJsonAsync(
            $"/internal/v1/media/{upload!.MediaId}/processing",
            new { status = "Failed", failureReason = "nope" });
        Assert.Equal(HttpStatusCode.Forbidden, patchDenied.StatusCode);

        PutOriginal(upload.MediaId, SampleBytes.Jpeg, "image/jpeg");
        var complete = await identity.PostAsync($"/internal/v1/media/avatars/{upload.MediaId}/complete", null);
        Assert.Equal(HttpStatusCode.OK, complete.StatusCode);

        var failed = await processor.PatchAsJsonAsync(
            $"/internal/v1/media/{upload.MediaId}/processing",
            new { status = "Failed", failureReason = "decode failed" });
        Assert.Equal(HttpStatusCode.OK, failed.StatusCode);
        var body = await failed.Content.ReadFromJsonAsync<MediaAssetResponse>();
        Assert.Equal(MediaStatus.Failed, body!.Status);
        Assert.Equal("decode failed", body.FailureReason);
    }

    [Fact]
    public async Task SweeperRemovesOnlyExpiredPendingUploads()
    {
        using var owner = CreatorClient();
        var expired = await StartAsync(owner, CoverBody());
        var active = await StartAsync(owner, CoverBody());
        PutOriginal(expired.MediaId, SampleBytes.Jpeg, MediaContentTypes.Jpeg);
        PutOriginal(active.MediaId, SampleBytes.Jpeg, MediaContentTypes.Jpeg);
        await ExpireAsync(expired.MediaId);

        var kept = new List<string> { active.MediaId };
        foreach (var status in new[] { MediaStatus.Uploaded, MediaStatus.Processing, MediaStatus.Ready, MediaStatus.Failed })
        {
            var started = await StartAsync(owner, CoverBody());
            PutOriginal(started.MediaId, SampleBytes.Jpeg, MediaContentTypes.Jpeg);
            await using var setup = _factory.Services.CreateAsyncScope();
            var db = setup.ServiceProvider.GetRequiredService<MediaDbContext>();
            var asset = await db.MediaAssets.SingleAsync(item => item.Id == Guid.Parse(started.MediaId));
            asset.Status = status;
            asset.UploadExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
            kept.Add(started.MediaId);
        }

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<IMediaCatalogService>().SweepExpiredUploadsAsync(CancellationToken.None);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync($"/api/v1/media/{expired.MediaId}")).StatusCode);
        Assert.False(await _factory.Blobs.ExistsAsync(MediaBlobNames.Original(Guid.Parse(expired.MediaId)), CancellationToken.None));
        foreach (var mediaId in kept)
        {
            Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/api/v1/media/{mediaId}")).StatusCode);
            Assert.True(await _factory.Blobs.ExistsAsync(MediaBlobNames.Original(Guid.Parse(mediaId)), CancellationToken.None));
        }
    }

    [Fact]
    public async Task DatabaseSchemaComesFromMigrations()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MediaDbContext>();
        Assert.NotEmpty(await db.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task HealthAndOpenApiAreAvailable()
    {
        using var client = _factory.CreateClient(token: null);
        var health = await client.GetAsync("/health");
        var openApi = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal(HttpStatusCode.OK, openApi.StatusCode);
        var json = await openApi.Content.ReadAsStringAsync();
        Assert.Contains("/api/v1/media/uploads", json);
    }

    private HttpClient CreatorClient() =>
        _factory.CreateClient(MediaTestTokens.User(
            permissions: [Permissions.User.MediaUploadOwn, Permissions.User.PostCreate]));

    private static object CoverBody() => new
    {
        kind = "Cover",
        fileName = "cover.jpg",
        contentType = "image/jpeg",
        sizeBytes = SampleBytes.Jpeg.Length
    };

    private static async Task<StartUploadResponse> StartAsync(HttpClient client, object body)
    {
        var response = await client.PostAsJsonAsync("/api/v1/media/uploads", body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<StartUploadResponse>())!;
    }

    private void PutOriginal(string mediaId, byte[] bytes, string contentType) =>
        _factory.Blobs.Put($"original/{mediaId}", bytes, contentType);

    private async Task MarkReadyAsync(string mediaId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MediaDbContext>();
        var asset = await db.MediaAssets.SingleAsync(item => item.Id == Guid.Parse(mediaId));
        asset.Status = MediaStatus.Ready;
        asset.ThumbnailBlobName = asset.OriginalBlobName;
        await db.SaveChangesAsync();
        _factory.Blobs.Put(asset.OriginalBlobName, SampleBytes.Jpeg, "image/jpeg");
    }

    private async Task ExpireAsync(string mediaId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MediaDbContext>();
        var asset = await db.MediaAssets.SingleAsync(item => item.Id == Guid.Parse(mediaId));
        asset.UploadExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();
    }

    private static async Task AssertCode(HttpResponseMessage response, string code)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(code, body.RootElement.GetProperty("code").GetString());
        Assert.True(body.RootElement.TryGetProperty("traceId", out _));
        Assert.True(body.RootElement.TryGetProperty("details", out _));
    }
}
