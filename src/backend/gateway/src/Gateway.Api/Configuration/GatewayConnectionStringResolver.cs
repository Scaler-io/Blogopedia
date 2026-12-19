namespace Gateway.Api.Configuration;

public static class GatewayConnectionStringResolver
{
    public const string ConnectionStringName = "GatewayDb";

    public static string Resolve(IConfiguration configuration)
    {
        var database = configuration.GetSection(GatewayDatabaseOptions.SectionName).Get<GatewayDatabaseOptions>()?.Name
            ?? new GatewayDatabaseOptions().Name;
        var useEnvironment = !string.IsNullOrWhiteSpace(configuration["POSTGRES_HOST"])
            || !string.IsNullOrWhiteSpace(configuration["POSTGRES_PORT"]);
        var configured = configuration.GetConnectionString(ConnectionStringName);

        return useEnvironment || string.IsNullOrWhiteSpace(configured)
            ? Build(configuration, database)
            : configured.Trim();
    }

    private static string Build(IConfiguration configuration, string database)
    {
        var host = FirstNonEmpty(configuration["POSTGRES_HOST"], "localhost");
        var port = FirstNonEmpty(configuration["POSTGRES_PORT"], "5432");
        var user = FirstNonEmpty(configuration["POSTGRES_USER"], "blogopedia");
        var password = FirstNonEmpty(configuration["POSTGRES_PASSWORD"], "blogopedia-local-postgres");
        return $"Host={host};Port={port};Database={database};Username={user};Password={password}";
    }

    private static string FirstNonEmpty(params string?[] values) =>
        values.First(value => !string.IsNullOrWhiteSpace(value))!.Trim();
}
