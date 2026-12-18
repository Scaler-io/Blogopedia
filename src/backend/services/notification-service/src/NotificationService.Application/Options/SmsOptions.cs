namespace NotificationService.Application.Options;

public sealed class SmsOptions
{
    public const string SectionName = "Sms";

    public string Provider { get; set; } = "Mailtrap";

    public string From { get; set; } = "Blogopedia";

    public MailtrapSmsOptions Mailtrap { get; set; } = new();
}

public sealed class MailtrapSmsOptions
{
    public string ApiEndpoint { get; set; } = string.Empty;

    public string ApiToken { get; set; } = string.Empty;

    public string Host { get; set; } = "sandbox.smtp.mailtrap.io";

    public int Port { get; set; } = 587;

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string FromAddress { get; set; } = "sms-gateway@blogopedia.dev";

    public string InboxDomain { get; set; } = "sms.blogopedia.dev";
}
