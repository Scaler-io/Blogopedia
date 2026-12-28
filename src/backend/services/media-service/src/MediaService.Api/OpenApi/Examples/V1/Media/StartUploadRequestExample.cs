using Blogopedia.Hosting;
using MediaService.Api.Contracts.V1.Media;

namespace MediaService.Api.OpenApi.Examples.V1.Media;

public sealed class StartUploadRequestExample : IOpenApiExample<StartUploadRequest>
{
    public StartUploadRequest GetExample() => new()
    {
        Kind = "Cover",
        FileName = "cover.jpg",
        ContentType = "image/jpeg",
        SizeBytes = 240_000
    };
}
