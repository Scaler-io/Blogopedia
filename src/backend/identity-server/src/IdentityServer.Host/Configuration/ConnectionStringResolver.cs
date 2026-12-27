namespace IdentityServer.Host.Configuration;

public static class ConnectionStringResolver
{
    public static IdentityStoreOptions Resolve(IConfiguration configuration)
    {
        var configured = configuration.GetSection(IdentityStoreOptions.SectionName).Get<IdentityStoreOptions>()
            ?? new IdentityStoreOptions();
        var useEnvironment = !string.IsNullOrWhiteSpace(configuration["POSTGRES_PORT"])
            || !string.IsNullOrWhiteSpace(configuration["POSTGRES_HOST"]);

        return new IdentityStoreOptions
        {
            IdsConfig = useEnvironment
                ? Build(configuration, "ids_config_db")
                : FirstNonEmpty(configured.IdsConfig, configuration.GetConnectionString("IdsConfig"), Build(configuration, "ids_config_db")),
            IdsOperational = useEnvironment
                ? Build(configuration, "ids_operational_db")
                : FirstNonEmpty(configured.IdsOperational, configuration.GetConnectionString("IdsOperational"), Build(configuration, "ids_operational_db")),
            AdminUsers = useEnvironment
                ? Build(configuration, "admin_users_db")
                : FirstNonEmpty(configured.AdminUsers, configuration.GetConnectionString("AdminUsers"), Build(configuration, "admin_users_db")),
            UserUsers = useEnvironment
                ? Build(configuration, "user_users_db")
                : FirstNonEmpty(configured.UserUsers, configuration.GetConnectionString("UserUsers"), Build(configuration, "user_users_db"))
        };
    }

    private static string Build(IConfiguration configuration, string database)
    {
        var host = FirstNonEmpty(configuration["POSTGRES_HOST"], "localhost");
        var port = FirstNonEmpty(configuration["POSTGRES_PORT"], "5432");
        var user = FirstNonEmpty(configuration["POSTGRES_USER"], "blogopedia");
        var password = FirstNonEmpty(configuration["POSTGRES_PASSWORD"], "blogopedia-local-postgres");
        return $"Host={host};Port={port};Database={database};Username={user};Password={password}";
    }

    private static string FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return string.Empty;
    }
}
