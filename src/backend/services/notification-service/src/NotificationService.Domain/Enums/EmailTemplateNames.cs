namespace NotificationService.Domain.Enums;

public static class EmailTemplateNames
{
    public const string AdminTwoFactor = "admin-two-factor";
    public const string AdminPasswordReset = "admin-password-reset";
    public const string AdminSecurityCode = "admin-security-code";
    public const string AdminSecurityChanged = "admin-security-changed";
    public const string AdminSecurityCodeSms = "admin-security-code-sms";
    public const string UserEmailConfirmation = "user-email-confirmation";
    public const string UserPasswordReset = "user-password-reset";
    public const string UserTwoFactor = "user-two-factor";
    public const string UserSecurityCode = "user-security-code";
    public const string UserSecurityChanged = "user-security-changed";
    public const string UserSecurityCodeSms = "user-security-code-sms";

    public static readonly IReadOnlyList<string> All =
    [
        AdminTwoFactor,
        AdminPasswordReset,
        AdminSecurityCode,
        AdminSecurityChanged,
        AdminSecurityCodeSms,
        UserEmailConfirmation,
        UserPasswordReset,
        UserTwoFactor,
        UserSecurityCode,
        UserSecurityChanged,
        UserSecurityCodeSms
    ];

    public static string FileName(string templateName) =>
        templateName.EndsWith("-sms", StringComparison.OrdinalIgnoreCase)
            ? $"{templateName}.txt"
            : $"{templateName}.html";
}
