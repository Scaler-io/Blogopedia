using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Blogopedia.Observability;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MimeKit;
using NotificationService.Application.Abstractions;
using NotificationService.Application.Options;
using NotificationService.Infrastructure.Email;

namespace NotificationService.Infrastructure.Sms;

public sealed class MailtrapSmsSender(
    IOptions<SmsOptions> smsOptions,
    IOptions<EmailOptions> emailOptions,
    IHttpClientFactory httpClientFactory,
    IHostEnvironment environment,
    DevelopmentLoggingSmsSender developmentFallback,
    Serilog.ILogger logger) : ISmsSender
{
    public async Task SendAsync(SmsMessage message, CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            var settings = smsOptions.Value;
            if (!string.Equals(settings.Provider, "Mailtrap", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"SMS provider {settings.Provider} is not registered.");
            }

            if (string.IsNullOrWhiteSpace(message.To))
            {
                throw new InvalidOperationException("SMS recipient phone number is required.");
            }

            if (!string.IsNullOrWhiteSpace(settings.Mailtrap.ApiEndpoint)
                && !string.IsNullOrWhiteSpace(settings.Mailtrap.ApiToken))
            {
                await SendViaHttpAsync(settings, message, cancellationToken);
                return;
            }

            var smtpUser = !string.IsNullOrWhiteSpace(settings.Mailtrap.Username)
                ? settings.Mailtrap.Username
                : emailOptions.Value.Mailtrap.Username;
            var smtpPassword = !string.IsNullOrWhiteSpace(settings.Mailtrap.Password)
                ? settings.Mailtrap.Password
                : emailOptions.Value.Mailtrap.Password;

            var host = !string.IsNullOrWhiteSpace(settings.Mailtrap.Host)
                ? settings.Mailtrap.Host
                : emailOptions.Value.Mailtrap.Host;

            if (MailtrapSmtpTransport.HasCredentials(smtpUser, smtpPassword)
                || MailtrapSmtpTransport.HasPartialCredentials(smtpUser, smtpPassword)
                || MailtrapSmtpTransport.IsLocalSandbox(host))
            {
                await SendViaMailtrapSandboxAsync(settings, emailOptions.Value, smtpUser, smtpPassword, message, cancellationToken);
                return;
            }

            if (environment.IsDevelopment())
            {
                await developmentFallback.SendAsync(message, cancellationToken);
                return;
            }

            throw new InvalidOperationException("Mailtrap SMS credentials are required.");
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private async Task SendViaHttpAsync(
        SmsOptions settings,
        SmsMessage message,
        CancellationToken cancellationToken)
    {
        using var client = httpClientFactory.CreateClient("MailtrapSms");
        using var request = new HttpRequestMessage(HttpMethod.Post, settings.Mailtrap.ApiEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.Mailtrap.ApiToken);
        request.Content = JsonContent.Create(new
        {
            from = settings.From,
            to = message.To,
            text = message.Body
        });

        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        logger.Here().Information("Mailtrap HTTP SMS endpoint accepted a message");
    }

    private async Task SendViaMailtrapSandboxAsync(
        SmsOptions settings,
        EmailOptions fallbackEmail,
        string username,
        string password,
        SmsMessage message,
        CancellationToken cancellationToken)
    {
        var digits = Regex.Replace(message.To, @"[^0-9]", string.Empty);
        if (string.IsNullOrWhiteSpace(digits))
        {
            digits = "recipient";
        }

        var host = !string.IsNullOrWhiteSpace(settings.Mailtrap.Host)
            ? settings.Mailtrap.Host
            : fallbackEmail.Mailtrap.Host;
        var port = settings.Mailtrap.Port > 0
            ? settings.Mailtrap.Port
            : fallbackEmail.Mailtrap.Port;
        var from = !string.IsNullOrWhiteSpace(settings.Mailtrap.FromAddress)
            ? settings.Mailtrap.FromAddress
            : fallbackEmail.FromAddress;
        var domain = !string.IsNullOrWhiteSpace(settings.Mailtrap.InboxDomain)
            ? settings.Mailtrap.InboxDomain
            : "sms.blogopedia.dev";

        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(settings.From, from));
        mime.To.Add(new MailboxAddress(message.To, $"sms-{digits}@{domain}"));
        mime.Subject = $"SMS to {message.To}";
        mime.Body = new BodyBuilder { TextBody = message.Body }.ToMessageBody();

        using var client = new SmtpClient();
        await MailtrapSmtpTransport.ConnectAsync(client, host, port, username, password, cancellationToken);
        await client.SendAsync(mime, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
        logger.Here().Information("Mailtrap sandbox captured an SMS message");
    }
}
