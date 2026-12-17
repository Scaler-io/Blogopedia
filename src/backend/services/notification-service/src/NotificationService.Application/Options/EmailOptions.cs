namespace NotificationService.Application.Options;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string Provider { get; set; } = "Mailtrap";

    public string FromAddress { get; set; } = "noreply@blogopedia.dev";

    public MailtrapOptions Mailtrap { get; set; } = new();
}

public sealed class MailtrapOptions
{
    public string Host { get; set; } = "sandbox.smtp.mailtrap.io";

    public int Port { get; set; } = 587;

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
