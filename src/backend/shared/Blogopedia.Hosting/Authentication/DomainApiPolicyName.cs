using Blogopedia.Contracts.Constants;

namespace Blogopedia.Hosting;

public sealed record DomainApiPolicyName(string? Tenant, IReadOnlyList<string> Permissions)
{
    public const string TenantPrefix = "tenant:";
    public const string PermissionPrefix = "perm:";
    public const char Separator = '|';

    public static bool TryParse(string? name, out DomainApiPolicyName policy)
    {
        policy = new DomainApiPolicyName(null, []);
        if (string.IsNullOrWhiteSpace(name))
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
                if (!DomainApiPermissionCatalog.IsKnown(permission, tenant))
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

        policy = new DomainApiPolicyName(tenant, permissions);
        return true;
    }
}
