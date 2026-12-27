namespace Blogopedia.Hosting;

public sealed record InternalApiPolicyName(string? Scope, IReadOnlyList<string> ClientIds)
{
    public const string ScopePrefix = "scope:";
    public const string ClientPrefix = "client:";
    public const char Separator = '|';

    public static string For(string scope, params string[] clientIds)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scope);
        if (!InternalApiCatalog.IsKnownScope(scope))
        {
            throw new ArgumentOutOfRangeException(nameof(scope), scope, "Unknown internal scope.");
        }

        foreach (var clientId in clientIds)
        {
            if (!InternalApiCatalog.IsKnownClient(clientId))
            {
                throw new ArgumentOutOfRangeException(nameof(clientIds), clientId, "Unknown machine client.");
            }
        }

        if (clientIds.Length == 0)
        {
            return ScopePrefix + scope;
        }

        return ScopePrefix + scope + Separator + string.Join(Separator, clientIds.Select(clientId => ClientPrefix + clientId));
    }

    public static bool TryParse(string? name, out InternalApiPolicyName policy)
    {
        policy = new InternalApiPolicyName(null, []);
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        if (string.Equals(name, DomainApiPolicies.Machine, StringComparison.OrdinalIgnoreCase))
        {
            policy = new InternalApiPolicyName(null, []);
            return true;
        }

        string? scope = null;
        var clientIds = new List<string>();
        foreach (var segment in name.Split(Separator, StringSplitOptions.TrimEntries))
        {
            if (segment.StartsWith(ScopePrefix, StringComparison.OrdinalIgnoreCase))
            {
                var value = segment[ScopePrefix.Length..];
                if (scope is not null || !InternalApiCatalog.IsKnownScope(value))
                {
                    return false;
                }

                scope = value;
            }
            else if (segment.StartsWith(ClientPrefix, StringComparison.OrdinalIgnoreCase))
            {
                var clientId = segment[ClientPrefix.Length..];
                if (!InternalApiCatalog.IsKnownClient(clientId))
                {
                    return false;
                }

                clientIds.Add(clientId);
            }
            else
            {
                return false;
            }
        }

        if (scope is null && clientIds.Count == 0)
        {
            return false;
        }

        policy = new InternalApiPolicyName(scope, clientIds);
        return true;
    }
}
