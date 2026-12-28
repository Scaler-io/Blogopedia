using System.Net.Http.Headers;
using Blogopedia.Contracts.Constants;
using Blogopedia.Hosting;
using MediaService.Infrastructure.Storage.Media;
using MediaService.Tests.Fixtures.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace MediaService.Tests.Fixtures.Factories;

public class MediaApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var postgres = LocalEnvironment.Load();
        builder.UseEnvironment("Development");
        builder.UseSetting("POSTGRES_HOST", postgres.Host);
        builder.UseSetting("POSTGRES_PORT", postgres.Port);
        builder.UseSetting("POSTGRES_USER", postgres.User);
        builder.UseSetting("POSTGRES_PASSWORD", postgres.Password);
        ConfigureStorage(builder);
        builder.UseSetting("MediaStorage:SweepIntervalSeconds", "3600");
        builder.UseSetting("MediaDatabase:MigrateOnStartup", "true");
        builder.UseSetting("RabbitMq:Enabled", "false");
        builder.UseSetting("Blogopedia:Authentication:Authority", "http://localhost:5100");
        builder.ConfigureTestServices(services =>
        {
            TrustTestTokens(services, BlogopediaAuthenticationSchemes.User, Audiences.BlogopediaApi);
            TrustTestTokens(services, BlogopediaAuthenticationSchemes.Machine, Audiences.BlogopediaInternal);
        });
    }

    protected virtual void ConfigureStorage(IWebHostBuilder builder)
    {
        builder.UseSetting("MediaStorage:UseInMemory", "true");
        builder.UseSetting("MediaDatabase:Name", "media_tests_db");
    }

    public HttpClient CreateClient(string? token, bool followRedirects = false)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = followRedirects });
        if (token is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return client;
    }

    public InMemoryMediaBlobStore Blobs => Services.GetRequiredService<InMemoryMediaBlobStore>();

    private static void TrustTestTokens(IServiceCollection services, string scheme, string audience)
    {
        services.PostConfigure<JwtBearerOptions>(scheme, options =>
        {
            options.Authority = null;
            options.MetadataAddress = null!;
            options.ConfigurationManager = null;
            options.TokenValidationParameters.ValidIssuers = null;
            options.TokenValidationParameters.ValidIssuer = MediaTestTokens.Issuer;
            options.TokenValidationParameters.ValidAudience = audience;
            options.TokenValidationParameters.IssuerSigningKey = MediaTestTokens.SigningKey;
        });
    }
}
