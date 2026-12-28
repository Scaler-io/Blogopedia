using AutoMapper;
using MediaService.Application.Mapping.Media;
using MediaService.Application.Options;
using MediaService.Application.Services.Media;
using MediaService.Application.Validators.Media;
using MediaService.Infrastructure.Storage.Media;
using MediaService.Tests.Fixtures.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace MediaService.Tests.Fixtures.Factories;

public static class CatalogServiceFactory
{
    public static (MediaCatalogService Service, FakeMediaAssetRepository Repository, InMemoryMediaBlobStore Blobs, FakeMediaEventPublisher Events)
        Create()
    {
        var repository = new FakeMediaAssetRepository();
        var blobs = new InMemoryMediaBlobStore(Microsoft.Extensions.Options.Options.Create(
            new MediaStorageOptions { PublicBlobEndpoint = "http://127.0.0.1:10000/devstoreaccount1" }));
        var events = new FakeMediaEventPublisher();
        var provider = new ServiceCollection()
            .AddLogging()
            .AddAutoMapper(_ => { }, typeof(MediaProfile).Assembly)
            .BuildServiceProvider();
        var mapper = provider.GetRequiredService<IMapper>();
        var service = new MediaCatalogService(
            repository,
            blobs,
            events,
            new StartUploadInputValidator(),
            new ProcessingUpdateInputValidator(),
            Microsoft.Extensions.Options.Options.Create(new MediaStorageOptions { UploadSasMinutes = 10, ReadSasMinutes = 5 }),
            Microsoft.Extensions.Options.Options.Create(new MediaLimitOptions()),
            mapper,
            new LoggerConfiguration().CreateLogger());
        return (service, repository, blobs, events);
    }
}
