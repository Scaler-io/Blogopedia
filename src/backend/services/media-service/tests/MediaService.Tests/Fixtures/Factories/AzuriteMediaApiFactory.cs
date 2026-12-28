using Azure.Storage.Blobs;
using MediaService.Application.Options;
using MediaService.Tests.Fixtures.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace MediaService.Tests.Fixtures.Factories;

public sealed class AzuriteMediaApiFactory : MediaApiFactory
{
    private const string ContainerName = "media-tests";

    // Public, well-known Azurite development account.
    private const string DevelopmentAccountKey =
        "Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==";

    private readonly string _endpoint = LocalEnvironment.AzuriteEndpoint();

    private string ConnectionString =>
        $"DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey={DevelopmentAccountKey};BlobEndpoint={_endpoint};";

    protected override void ConfigureStorage(IWebHostBuilder builder)
    {
        builder.UseSetting("MediaStorage:UseInMemory", "false");
        builder.UseSetting("MediaStorage:ConnectionString", ConnectionString);
        builder.UseSetting("MediaStorage:ContainerName", ContainerName);
        builder.UseSetting("MediaStorage:PublicBlobEndpoint", _endpoint);
        builder.ConfigureTestServices(services =>
            services.PostConfigure<MediaStorageOptions>(options => options.CorsOrigins = []));

        builder.UseSetting("MediaDatabase:Name", "media_azurite_tests_db");
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await new BlobContainerClient(ConnectionString, ContainerName).DeleteIfExistsAsync();
    }
}
