using Blogopedia.Contracts.Constants;

namespace Gateway.Api.Services.Authorization;

public sealed record GatewayPolicyName(string? Tenant, IReadOnlyList<string> Permissions)
{
    public const string Anonymous = "anonymous";
    public const string Default = "default";
    public const string TenantPrefix = "tenant:";
    public const string PermissionPrefix = "perm:";
    public const char Separator = '|';

    public static bool IsBuiltIn(string? name) =>
        string.Equals(name, Anonymous, StringComparison.OrdinalIgnoreCase)
        || string.Equals(name, Default, StringComparison.OrdinalIgnoreCase);

    public static bool TryParse(string? name, out GatewayPolicyName policy)
    {
        policy = new GatewayPolicyName(null, []);
        if (string.IsNullOrWhiteSpace(name) || IsBuiltIn(name))
        {
            return false;
        }

        string? tenant = null;
        var permissions = new List<string>();
        foreach (var segment in name.Split(Separator, StringSplitOptions.TrimEntries))
        {
            if (segment.StartsWith(TenantPrefix, StringComparison.OrdinalIgnoreCase))
            {
                var value = segment[TenantPrefix.Length..];
                if (tenant is not null || value is not (Tenants.Admin or Tenants.User))
                {
                    return false;
                }

                tenant = value;
            }
            else if (segment.StartsWith(PermissionPrefix, StringComparison.OrdinalIgnoreCase))
            {
                var permission = segment[PermissionPrefix.Length..];
                if (!PermissionCatalog.IsKnown(permission, tenant))
                {
                    return false;
                }

                permissions.Add(permission);
            }
            else
            {
                return false;
            }
        }

        if (tenant is null && permissions.Count == 0)
        {
            return false;
        }

        policy = new GatewayPolicyName(tenant, permissions);
        return true;
    }

    public static bool IsValid(string? name) =>
        string.IsNullOrWhiteSpace(name) || IsBuiltIn(name) || TryParse(name, out _);
}
