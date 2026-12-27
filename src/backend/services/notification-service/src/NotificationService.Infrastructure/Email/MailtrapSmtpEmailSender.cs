using Blogopedia.Observability;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MimeKit;
using NotificationService.Application.Abstractions;
using NotificationService.Application.Options;

namespace NotificationService.Infrastructure.Email;

public sealed class MailtrapSmtpEmailSender(
    IOptions<EmailOptions> options,
    IOptions<AzureStorageOptions> storageOptions,
    IHostEnvironment environment,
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

            var mime = new MimeMessage();
            mime.From.Add(MailboxAddress.Parse(settings.FromAddress));
            mime.To.Add(MailboxAddress.Parse(message.To));
            mime.Subject = message.Subject;

            var builder = new BodyBuilder();
            EmailLinkedImages.AddLinkedImages(
                builder,
                message.HtmlBody,
                EmailLinkedImages.ResolveIllustrationDirectory(environment, storageOptions.Value.TemplateDirectory));
            mime.Body = builder.ToMessageBody();

            using var client = new SmtpClient();
            await MailtrapSmtpTransport.ConnectAsync(
                client,
                settings.Mailtrap.Host,
                settings.Mailtrap.Port,
                settings.Mailtrap.Username,
                settings.Mailtrap.Password,
                cancellationToken);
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
