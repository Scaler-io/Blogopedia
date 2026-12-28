using Blogopedia.Hosting;
using MediaService.Api.Contracts.V1.Media;

namespace MediaService.Api.OpenApi.Examples.V1.Media;

public sealed class StartUploadResponseExample : IOpenApiExample<StartUploadResponse>
{
    public StartUploadResponse GetExample() => new()
    {
        MediaId = "0f8fad5b-d9cb-469f-a165-70867728950e",
        UploadUrl = "http://127.0.0.1:10000/devstoreaccount1/media/original/0f8fad5b-d9cb-469f-a165-70867728950e?sv=sas",
        RequiredHeaders = new Dictionary<string, string>
        {
            ["x-ms-blob-type"] = "BlockBlob",
            ["Content-Type"] = "image/jpeg"
        },
        ExpiresAt = DateTimeOffset.Parse("2026-12-28T00:10:00Z")
    };
}
