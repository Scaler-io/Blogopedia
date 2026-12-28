using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Blogopedia.Contracts.Constants;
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
public sealed class MediaSasTests(AzuriteMediaApiFactory factory) : IClassFixture<AzuriteMediaApiFactory>
{
    [Fact]
    public async Task ValidSasStoresAndServesTheBlob()
    {
        using var owner = CreatorClient();
        var started = await StartAsync(owner);

        Assert.Equal(HttpStatusCode.Created, await PutAsync(started.UploadUrl, started));
        using var complete = await owner.PostAsync($"/api/v1/media/{started.MediaId}/complete", null);
        Assert.Equal(HttpStatusCode.OK, complete.StatusCode);

        using var file = await owner.GetAsync($"/api/v1/media/{started.MediaId}/file");
        Assert.Equal(HttpStatusCode.Redirect, file.StatusCode);
        using var storage = new HttpClient();
        Assert.Equal(SampleBytes.Pdf, await storage.GetByteArrayAsync(file.Headers.Location));
    }

    [Fact]
    public async Task TamperedSasIsRejectedAndCompleteReportsMissingBlob()
    {
        using var owner = CreatorClient();
        var started = await StartAsync(owner);
        var tampered = started.UploadUrl.Replace("sig=", "sig=tampered", StringComparison.Ordinal);

        Assert.Equal(HttpStatusCode.Forbidden, await PutAsync(tampered, started));
        await AssertCompleteFailsAsync(owner, started.MediaId, MediaErrors.BlobMissingCode);
    }

    [Fact]
    public async Task SasForAnotherBlobIsRejectedAndCompleteReportsMissingBlob()
    {
        using var owner = CreatorClient();
        var started = await StartAsync(owner);
        var other = await StartAsync(owner);
        var wrongBlob = other.UploadUrl.Replace(other.MediaId, started.MediaId, StringComparison.Ordinal);

        Assert.Equal(HttpStatusCode.Forbidden, await PutAsync(wrongBlob, started));
        await AssertCompleteFailsAsync(owner, started.MediaId, MediaErrors.BlobMissingCode);
    }

    [Fact]
    public async Task ExpiredSasIsRejectedAndCompleteReportsExpiredUpload()
    {
        using var owner = CreatorClient();
        var started = await StartAsync(owner);
        var mediaId = Guid.Parse(started.MediaId);
        var expiredAt = DateTimeOffset.UtcNow.AddSeconds(-30);
        var blobs = factory.Services.GetRequiredService<IMediaBlobStore>();
        var expired = await blobs.CreateWriteSasAsync(
            MediaBlobNames.Original(mediaId), MediaContentTypes.Pdf, expiredAt, CancellationToken.None);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MediaDbContext>();
            var asset = await db.MediaAssets.SingleAsync(item => item.Id == mediaId);
            asset.UploadExpiresAt = expiredAt;
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.Forbidden, await PutAsync(expired.ToString(), started));
        await AssertCompleteFailsAsync(owner, started.MediaId, MediaErrors.UploadExpiredCode);
    }

    private HttpClient CreatorClient() =>
        factory.CreateClient(MediaTestTokens.User(
            permissions: [Permissions.User.MediaUploadOwn, Permissions.User.PostCreate]));

    private static async Task<StartUploadResponse> StartAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/media/uploads", new
        {
            kind = MediaKind.Attachment,
            fileName = "notes.pdf",
            contentType = MediaContentTypes.Pdf,
            sizeBytes = SampleBytes.Pdf.Length
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<StartUploadResponse>())!;
    }

    private static async Task<HttpStatusCode> PutAsync(string url, StartUploadResponse started)
    {
        using var storage = new HttpClient();
        using var content = new ByteArrayContent(SampleBytes.Pdf);
        content.Headers.ContentType = new MediaTypeHeaderValue(MediaContentTypes.Pdf);
        using var request = new HttpRequestMessage(HttpMethod.Put, url) { Content = content };
        request.Headers.Add("x-ms-blob-type", started.RequiredHeaders["x-ms-blob-type"]);
        using var response = await storage.SendAsync(request);
        return response.StatusCode;
    }

    private static async Task AssertCompleteFailsAsync(HttpClient client, string mediaId, string code)
    {
        using var response = await client.PostAsync($"/api/v1/media/{mediaId}/complete", null);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(code, body.RootElement.GetProperty("code").GetString());
    }
}
