namespace IdentityServer.Host.Services;

internal sealed class UserAuthReturnTicket
{
    public string ReturnUrl { get; set; } = string.Empty;

    public long ExpiresUnix { get; set; }
}
