using System.Security.Cryptography;
using Blogopedia.Contracts.Constants;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace MediaService.Tests.Fixtures.Data;

public static class MediaTestTokens
{
    public const string Issuer = "https://media-tests.local";

    public static readonly SymmetricSecurityKey SigningKey = new(RandomNumberGenerator.GetBytes(32));

    public static string User(
        string subject = "user-1",
        string tenant = Tenants.User,
        params string[] permissions) =>
        Create(Audiences.BlogopediaApi, new Dictionary<string, object>
        {
            [ClaimNames.Subject] = subject,
            [ClaimNames.Tenant] = tenant,
            [ClaimNames.ClientId] = Clients.UserWeb,
            [ClaimNames.Permission] = permissions
        });

    public static string Admin(params string[] permissions) =>
        User("admin-1", Tenants.Admin, permissions);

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
