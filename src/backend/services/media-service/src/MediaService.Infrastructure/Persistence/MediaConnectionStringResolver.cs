using MediaService.Infrastructure.Options;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace MediaService.Infrastructure.Persistence;

public static class MediaConnectionStringResolver
{
    public const string ConnectionStringName = "MediaDb";

    public static string Resolve(IConfiguration configuration) => Build(configuration).ConnectionString;

    public static string Admin(IConfiguration configuration)
    {
        var builder = Build(configuration);
        builder.Database = "postgres";
        return builder.ConnectionString;
    }

    private static NpgsqlConnectionStringBuilder Build(IConfiguration configuration)
    {
        var useEnvironment = !string.IsNullOrWhiteSpace(configuration["POSTGRES_HOST"])
            || !string.IsNullOrWhiteSpace(configuration["POSTGRES_PORT"]);
        var configured = configuration.GetConnectionString(ConnectionStringName);
        if (!useEnvironment && !string.IsNullOrWhiteSpace(configured))
        {
            return new NpgsqlConnectionStringBuilder(configured.Trim());
        }

        var password = configuration["POSTGRES_PASSWORD"];
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                $"Media database is not configured. Set POSTGRES_PASSWORD or ConnectionStrings:{ConnectionStringName}.");
        }

        var database = configuration.GetSection(MediaDatabaseOptions.SectionName).Get<MediaDatabaseOptions>()?.Name
            ?? new MediaDatabaseOptions().Name;
        return new NpgsqlConnectionStringBuilder
        {
            Host = FirstNonEmpty(configuration["POSTGRES_HOST"], "localhost"),
            Port = int.Parse(FirstNonEmpty(configuration["POSTGRES_PORT"], "5432")),
            Database = database,
            Username = FirstNonEmpty(configuration["POSTGRES_USER"], "blogopedia"),
            Password = password
        };
    }

    private static string FirstNonEmpty(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
}
