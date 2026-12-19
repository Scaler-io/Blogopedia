using System.Reflection;
using Blogopedia.Contracts.Constants;

namespace Gateway.Api.Services.Authorization;

public static class PermissionCatalog
{
    public static readonly IReadOnlyList<string> AdminPermissions = ReadConstants(typeof(Permissions.Admin));

    public static readonly IReadOnlyList<string> UserPermissions = ReadConstants(typeof(Permissions.User));

    public static bool IsKnown(string permission, string? tenant) => tenant switch
    {
        Tenants.Admin => AdminPermissions.Contains(permission, StringComparer.Ordinal),
        Tenants.User => UserPermissions.Contains(permission, StringComparer.Ordinal),
        _ => AdminPermissions.Contains(permission, StringComparer.Ordinal)
            || UserPermissions.Contains(permission, StringComparer.Ordinal)
    };

    private static IReadOnlyList<string> ReadConstants(Type type) =>
        type.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();
}
