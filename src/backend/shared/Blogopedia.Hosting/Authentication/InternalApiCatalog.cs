using System.Reflection;
using Blogopedia.Contracts.Constants;

namespace Blogopedia.Hosting;

public static class InternalApiCatalog
{
    private static readonly HashSet<string> InteractiveClients = new(StringComparer.Ordinal)
    {
        Clients.AdminSpa,
        Clients.UserSpa,
        Clients.Mobile,
        Clients.GatewaySpa
    };

    public static readonly IReadOnlyList<string> Scopes = ReadInternalScopes();

    public static readonly IReadOnlyList<string> MachineClients = ReadMachineClients();

    public static bool IsKnownScope(string scope) =>
        Scopes.Contains(scope, StringComparer.Ordinal);

    public static bool IsKnownClient(string clientId) =>
        MachineClients.Contains(clientId, StringComparer.Ordinal);

    private static IReadOnlyList<string> ReadInternalScopes() =>
        typeof(Scopes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .Where(scope => scope.EndsWith(".internal", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();

    private static IReadOnlyList<string> ReadMachineClients() =>
        typeof(Clients)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .Where(clientId => !InteractiveClients.Contains(clientId))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();
}
