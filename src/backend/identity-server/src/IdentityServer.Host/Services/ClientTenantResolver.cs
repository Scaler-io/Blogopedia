using Blogopedia.Contracts.Constants;
using Duende.IdentityServer.Stores;

namespace IdentityServer.Host.Services;

public sealed class ClientTenantResolver(IServiceScopeFactory scopes)
{
    public string? Resolve(string clientId)
    {
        using var scope = scopes.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IClientStore>();
        var client = store.FindClientByIdAsync(clientId, CancellationToken.None).GetAwaiter().GetResult();
        if (client is null)
        {
            return Fallback(clientId);
        }

        if (client.Properties.TryGetValue(IdentityClientProperties.Tenant, out var tenant)
            && !string.IsNullOrWhiteSpace(tenant))
        {
            return tenant;
        }

        return Fallback(clientId);
    }

    private static string? Fallback(string clientId) => clientId switch
    {
        Clients.AdminSpa or Clients.GatewaySpa => Tenants.Admin,
        Clients.UserSpa or Clients.UserWeb or Clients.Mobile => Tenants.User,
        _ => null
    };
}
