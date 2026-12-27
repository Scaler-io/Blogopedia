using Blogopedia.Contracts.Constants;
using Microsoft.AspNetCore.Identity;

namespace IdentityServer.Host.Identity;

public sealed class UserUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;

    public string AccountStatus { get; set; } = AccountStatuses.PendingEmailConfirmation;

    public string AccountType { get; set; } = AccountTypes.Reader;

    public string TwoFactorChannel { get; set; } = AdminSecurityChannels.Email;

    public DateTimeOffset? PasswordChangedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? LastLoginAt { get; set; }

    public bool IsActive => string.Equals(AccountStatus, AccountStatuses.Active, StringComparison.Ordinal);
}
