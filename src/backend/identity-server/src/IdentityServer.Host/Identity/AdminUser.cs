using Blogopedia.Contracts.Constants;
using Microsoft.AspNetCore.Identity;

namespace IdentityServer.Host.Identity;

public sealed class AdminUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public string TwoFactorChannel { get; set; } = AdminSecurityChannels.Email;

    public DateTimeOffset? PasswordChangedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? LastLoginAt { get; set; }
}
