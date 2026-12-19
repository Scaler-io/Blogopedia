using System.Security.Cryptography;
using Blogopedia.Contracts.Constants;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Gateway.Tests.Fixtures;

/// <summary>Signs tokens with a per-run key that only the test host trusts.</summary>
public static class TestTokens
{
    public const string Issuer = "https://gateway-tests.local";

    public static readonly SymmetricSecurityKey SigningKey = new(RandomNumberGenerator.GetBytes(32));

    public static string Admin(params string[] permissions) =>
        Create(new Dictionary<string, object>
        {
            [ClaimNames.Subject] = Guid.NewGuid().ToString(),
            [ClaimNames.Tenant] = Tenants.Admin,
            [ClaimNames.Name] = "Gateway Test Admin",
            [ClaimNames.Role] = Roles.GatewayAdmin,
            [ClaimNames.Permission] = permissions
        });

    public static string GatewayAdmin() => Admin(
        Permissions.Admin.GatewayConfigRead,
        Permissions.Admin.GatewayApiManage,
        Permissions.Admin.GatewaySubscriptionManage);

    public static string User(params string[] permissions) =>
        Create(new Dictionary<string, object>
        {
            [ClaimNames.Subject] = Guid.NewGuid().ToString(),
            [ClaimNames.Tenant] = Tenants.User,
            [ClaimNames.Name] = "Gateway Test User",
            [ClaimNames.Permission] = permissions
        });

    public static string Machine(params string[] permissions) =>
        Create(new Dictionary<string, object>
        {
            [ClaimNames.ClientId] = "gateway-tests-machine",
            [ClaimNames.Tenant] = Tenants.Admin,
            [ClaimNames.Permission] = permissions
        });

    private static string Create(Dictionary<string, object> claims) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audiences.BlogopediaApi,
            Claims = claims,
            Expires = DateTime.UtcNow.AddMinutes(10),
            SigningCredentials = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256)
        });
}
