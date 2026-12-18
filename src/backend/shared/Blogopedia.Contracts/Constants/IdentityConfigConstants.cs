namespace Blogopedia.Contracts.Constants;

public static class IdentityConfigEntityTypes
{
    public const string Client = "Client";
    public const string ClientSecret = "ClientSecret";
    public const string ApiResource = "ApiResource";
    public const string ApiScope = "ApiScope";
    public const string IdentityResource = "IdentityResource";
}

public static class IdentityConfigActions
{
    public const string Created = "Created";
    public const string Updated = "Updated";
    public const string Deleted = "Deleted";
    public const string SecretCreated = "SecretCreated";
    public const string SecretRevoked = "SecretRevoked";
}

public static class IdentityClientProperties
{
    public const string Tenant = "tenant";
}
