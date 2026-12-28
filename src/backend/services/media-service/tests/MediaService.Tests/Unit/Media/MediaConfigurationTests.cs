using MediaService.Application.Options;
using MediaService.Infrastructure.Persistence;
using MediaService.Infrastructure.Storage.Media;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Serilog;

namespace MediaService.Tests.Unit.Media;

[Trait("Category", "Unit")]
public sealed class MediaConfigurationTests
{
    [Fact]
    public void DatabaseWithoutCredentialsIsRejected()
    {
        var configuration = Configuration(new() { ["POSTGRES_HOST"] = "postgres" });

        Assert.Throws<InvalidOperationException>(() => MediaConnectionStringResolver.Resolve(configuration));
    }

    [Fact]
    public void AdminConnectionFollowsConfiguredConnectionString()
    {
        var configuration = Configuration(new()
        {
            ["ConnectionStrings:MediaDb"] = "Host=db;Port=6543;Database=media_db;Username=media;Password=test"
        });

        var admin = new NpgsqlConnectionStringBuilder(MediaConnectionStringResolver.Admin(configuration));

        Assert.Equal("db", admin.Host);
        Assert.Equal(6543, admin.Port);
        Assert.Equal("postgres", admin.Database);
    }

    [Theory]
    [InlineData("http://127.0.0.1:10010/devstoreaccount1", "http://127.0.0.1:10010/devstoreaccount1/media/original/a")]
    [InlineData("https://cdn.example.test", "https://cdn.example.test/media/original/a")]
    [InlineData("", "http://127.0.0.1:10000/devstoreaccount1/media/original/a")]
    public async Task SasUrlUsesPublicBlobEndpoint(string endpoint, string expected)
    {
        var store = new AzureMediaBlobStore(
            Microsoft.Extensions.Options.Options.Create(new MediaStorageOptions
            {
                ConnectionString = "UseDevelopmentStorage=true",
                PublicBlobEndpoint = endpoint
            }),
            new LoggerConfiguration().CreateLogger());

        var sas = await store.CreateReadSasAsync("original/a", DateTimeOffset.UtcNow.AddMinutes(5), CancellationToken.None);

        Assert.Equal(expected, sas.GetLeftPart(UriPartial.Path));
        Assert.Contains("sig=", sas.Query);
    }

    private static IConfiguration Configuration(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}
