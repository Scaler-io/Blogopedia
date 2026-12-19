using System.Net.Http.Headers;
using Blogopedia.Contracts.Constants;
using Gateway.Api.Services.Proxy;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Gateway.Tests.Fixtures;

[CollectionDefinition(Name)]
public sealed class GatewayCollection : ICollectionFixture<GatewayFactory>
{
    public const string Name = "gateway";
}

/// <summary>
/// Gateway host on a throwaway <c>gateway_tests_db</c> in the local compose Postgres.
/// Tokens come from <see cref="TestTokens"/> instead of Identity Server.
/// </summary>
public sealed class GatewayFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string DatabaseName = "gateway_tests_db";

    private readonly LocalPostgres _postgres = LocalEnvironment.Load();

    public UpstreamServer Upstream { get; } = new();

    public async Task InitializeAsync()
    {
        await DropDatabaseAsync();
        await Upstream.StartAsync();
        _ = Services;
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await Upstream.DisposeAsync();
    }

    public HttpClient CreateClient(string? token)
    {
        var client = CreateClient();
        if (token is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return client;
    }

    public Task RefreshConfigAsync() =>
        Services.GetRequiredService<IGatewayConfigRefresher>().RefreshAsync(CancellationToken.None);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("POSTGRES_HOST", _postgres.Host);
        builder.UseSetting("POSTGRES_PORT", _postgres.Port);
        builder.UseSetting("POSTGRES_USER", _postgres.User);
        builder.UseSetting("POSTGRES_PASSWORD", _postgres.Password);
        builder.UseSetting("Gateway:Database:Name", DatabaseName);
        builder.UseSetting("Gateway:ConfigRefresh:IntervalSeconds", "3600");
        builder.UseSetting("Observability:OpenTelemetry:Enabled", "false");
        builder.ConfigureTestServices(services =>
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.Authority = null;
                options.MetadataAddress = null!;
                options.ConfigurationManager = null;
                options.TokenValidationParameters.ValidIssuers = null;
                options.TokenValidationParameters.ValidIssuer = TestTokens.Issuer;
                options.TokenValidationParameters.ValidAudience = Audiences.BlogopediaApi;
                options.TokenValidationParameters.IssuerSigningKey = TestTokens.SigningKey;
            }));
    }

    private async Task DropDatabaseAsync()
    {
        await using var connection = new NpgsqlConnection(_postgres.Connection("postgres"));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS {DatabaseName} WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }
}
