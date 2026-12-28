using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Duende.IdentityServer.EntityFramework.Options;
using IdentityServer.Host.Identity;
using IdentityServer.Host.Seed;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IdentityServer.Tests;

[CollectionDefinition("identity-server")]
public sealed class IdentityServerCollection : ICollectionFixture<IdentityServerFixture>
{
}

public sealed class IdentityServerFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public IdentitySeedOptions SeedOptions => Services.GetRequiredService<IdentitySeedOptions>();

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<IdentitySeeder>();
        await seeder.SeedAsync();

        var users = scope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
        foreach (var account in SeedAccounts)
        {
            var user = await users.FindByEmailAsync(account.Email)
                ?? throw new InvalidOperationException($"Seed account {account.Email} was not found.");
            if (await users.CheckPasswordAsync(user, account.Password))
            {
                continue;
            }

            var restored = await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), account.Password);
            if (!restored.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to restore seed account {account.Email}: {string.Join(", ", restored.Errors.Select(error => error.Description))}");
            }
        }
    }

    public string SeedPassword(string userName) =>
        SeedAccounts.Single(account => account.UserName == userName).Password;

    private IReadOnlyList<SeedAccount> SeedAccounts =>
        [SeedOptions.Admin, SeedOptions.ContentManager, SeedOptions.IdentityAdmin, SeedOptions.GatewayAdmin];

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        var postgres = LocalEnvironment.Load();
        builder.UseSetting("POSTGRES_HOST", postgres.Host);
        builder.UseSetting("POSTGRES_PORT", postgres.Port);
        builder.UseSetting("POSTGRES_USER", postgres.User);
        builder.UseSetting("POSTGRES_PASSWORD", postgres.Password);
        builder.UseSetting("ConnectionStrings:IdsConfig", postgres.Connection("ids_config_db"));
        builder.UseSetting("ConnectionStrings:IdsOperational", postgres.Connection("ids_operational_db"));
        builder.UseSetting("ConnectionStrings:AdminUsers", postgres.Connection("admin_users_db"));
        builder.UseSetting("ConnectionStrings:UserUsers", postgres.Connection("user_users_db"));
        builder.UseSetting("Observability:OpenTelemetry:Enabled", "false");
        builder.UseSetting("RabbitMq:Enabled", "false");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IIdentityEmailEventPublisher>();
            services.AddSingleton<RecordingIdentityEmailEventPublisher>();
            services.AddSingleton<IIdentityEmailEventPublisher>(sp => sp.GetRequiredService<RecordingIdentityEmailEventPublisher>());
            services.PostConfigure<OperationalStoreOptions>(options => options.EnableTokenCleanup = false);
            foreach (var descriptor in services.Where(service => service.ImplementationType?.Name == "TokenCleanupHost").ToList())
            {
                services.Remove(descriptor);
            }
        });
    }
}

public sealed class RecordingIdentityEmailEventPublisher : IIdentityEmailEventPublisher
{
    private readonly List<object> _messages = [];
    private readonly object _gate = new();

    public IReadOnlyList<object> Messages
    {
        get
        {
            lock (_gate)
            {
                return _messages.ToList();
            }
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _messages.Clear();
        }
    }

    public Task PublishAsync<T>(T message, CancellationToken cancellationToken = default)
        where T : class
    {
        lock (_gate)
        {
            _messages.Add(message);
        }

        return Task.CompletedTask;
    }
}

internal sealed record LocalPostgres(string Host, string Port, string User, string Password)
{
    public string Connection(string database) =>
        $"Host={Host};Port={Port};Database={database};Username={User};Password={Password}";
}

internal static class LocalEnvironment
{
    public static LocalPostgres Load()
    {
        var values = ReadDeployEnv();
        return new LocalPostgres(
            Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "localhost",
            Environment.GetEnvironmentVariable("POSTGRES_PORT") ?? values.GetValueOrDefault("POSTGRES_PORT") ?? "5432",
            Environment.GetEnvironmentVariable("POSTGRES_USER") ?? values.GetValueOrDefault("POSTGRES_USER") ?? "blogopedia",
            Environment.GetEnvironmentVariable("POSTGRES_PASSWORD") ?? values.GetValueOrDefault("POSTGRES_PASSWORD") ?? "blogopedia-local-postgres");
    }

    public static string JaegerUiUrl()
    {
        var values = ReadDeployEnv();
        var port = Environment.GetEnvironmentVariable("JAEGER_UI_PORT") ?? values.GetValueOrDefault("JAEGER_UI_PORT") ?? "16686";
        return $"http://localhost:{port}";
    }

    private static Dictionary<string, string> ReadDeployEnv()
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var path = FindDeployEnv();
        if (path is null)
        {
            return result;
        }

        foreach (var line in File.ReadAllLines(path))
        {
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#'))
            {
                continue;
            }

            var separator = line.IndexOf('=');
            if (separator <= 0)
            {
                continue;
            }

            result[line[..separator].Trim()] = line[(separator + 1)..].Trim();
        }

        return result;
    }

    private static string? FindDeployEnv()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "deploy", ".env");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }
}

internal static class HtmlForm
{
    public static string Token(string html)
    {
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"|value=\"([^\"]+)\"[^>]*name=\"__RequestVerificationToken\"");
        if (!match.Success)
        {
            throw new InvalidOperationException("Antiforgery token was not found.");
        }

        return match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
    }

}

internal static class Pkce
{
    public static (string Verifier, string Challenge) Create()
    {
        var verifier = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
        var challenge = Convert.ToBase64String(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
        return (verifier, challenge);
    }
}
