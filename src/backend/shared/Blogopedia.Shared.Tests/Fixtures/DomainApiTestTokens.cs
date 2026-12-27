using System.Security.Cryptography;
using Blogopedia.Contracts.Constants;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Blogopedia.Shared.Tests.Fixtures;

internal static class DomainApiTestTokens
{
    public const string Issuer = "https://domain-api-tests.local";

    public static readonly SymmetricSecurityKey SigningKey = new(RandomNumberGenerator.GetBytes(32));

    public static string User(params string[] permissions) =>
        Create(Audiences.BlogopediaApi, new Dictionary<string, object>
        {
            [ClaimNames.Subject] = "user-1",
            [ClaimNames.Tenant] = Tenants.User,
            [ClaimNames.ClientId] = Clients.UserSpa,
            [ClaimNames.Permission] = permissions
        });

    public static string Machine(string clientId, params string[] scopes) =>
        Create(Audiences.BlogopediaInternal, new Dictionary<string, object>
        {
            [ClaimNames.ClientId] = clientId,
            [ClaimNames.Scope] = scopes
        });

    private static string Create(string audience, Dictionary<string, object> claims) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = audience,
            Claims = claims,
            Expires = DateTime.UtcNow.AddMinutes(10),
            SigningCredentials = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256)
        });
}
