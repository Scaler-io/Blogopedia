using Blogopedia.Observability;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using NotificationService.Application.Abstractions;
using NotificationService.Application.Options;

namespace NotificationService.Infrastructure.Email;

public sealed class MailtrapSmtpEmailSender(
    IOptions<EmailOptions> options,
    Serilog.ILogger logger) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var settings = options.Value;
            if (!string.Equals(settings.Provider, "Mailtrap", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Email provider {settings.Provider} is not registered.");
            }

            if (string.IsNullOrWhiteSpace(settings.Mailtrap.Username) || string.IsNullOrWhiteSpace(settings.Mailtrap.Password))
            {
                throw new InvalidOperationException("Mailtrap username and password are required.");
            }

            var mime = new MimeMessage();
            mime.From.Add(MailboxAddress.Parse(settings.FromAddress));
            mime.To.Add(MailboxAddress.Parse(message.To));
            mime.Subject = message.Subject;
            mime.Body = new BodyBuilder { HtmlBody = message.HtmlBody }.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(settings.Mailtrap.Host, settings.Mailtrap.Port, SecureSocketOptions.StartTls, cancellationToken);
            await client.AuthenticateAsync(settings.Mailtrap.Username, settings.Mailtrap.Password, cancellationToken);
            await client.SendAsync(mime, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
            logger.Here().Information("Mailtrap accepted a message for template send");
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
