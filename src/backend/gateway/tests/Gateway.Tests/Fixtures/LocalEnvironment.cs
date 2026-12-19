namespace Gateway.Tests.Fixtures;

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
