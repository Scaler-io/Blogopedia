namespace Blogopedia.Contracts.Constants;

public static class AdminSecurityPurposes
{
    public const string Login = "Login";
    public const string PasswordChange = "PasswordChange";
    public const string PhoneVerify = "PhoneVerify";
    public const string TwoFactorToggle = "TwoFactorToggle";
    public const string IdentityConfigChange = "IdentityConfigChange";
}

public static class AdminSecurityChannels
{
    public const string Email = "Email";
    public const string Sms = "Sms";
}

public static class AdminSecurityChanges
{
    public const string PasswordChanged = "PasswordChanged";
    public const string PhoneVerified = "PhoneVerified";
    public const string TwoFactorEnabled = "TwoFactorEnabled";
    public const string TwoFactorDisabled = "TwoFactorDisabled";
    public const string TwoFactorChannelChanged = "TwoFactorChannelChanged";
}
