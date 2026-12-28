namespace MediaService.Tests.Fixtures.Data;

internal static class LocalEnvironment
{
    public static LocalPostgres Load()
    {
        var values = ReadDeployEnv();
        return new LocalPostgres(
            Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "localhost",
            Environment.GetEnvironmentVariable("POSTGRES_PORT") ?? values.GetValueOrDefault("POSTGRES_PORT") ?? "5432",
            Environment.GetEnvironmentVariable("POSTGRES_USER") ?? values.GetValueOrDefault("POSTGRES_USER") ?? "blogopedia",
            Environment.GetEnvironmentVariable("POSTGRES_PASSWORD") ?? values.GetValueOrDefault("POSTGRES_PASSWORD")
                ?? throw new InvalidOperationException("Set POSTGRES_PASSWORD or create deploy/.env to run Media integration tests."));
    }

    public static string AzuriteEndpoint()
    {
        var port = Environment.GetEnvironmentVariable("AZURITE_BLOB_PORT")
            ?? ReadDeployEnv().GetValueOrDefault("AZURITE_BLOB_PORT")
            ?? "10000";
        return $"http://127.0.0.1:{port}/devstoreaccount1";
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
