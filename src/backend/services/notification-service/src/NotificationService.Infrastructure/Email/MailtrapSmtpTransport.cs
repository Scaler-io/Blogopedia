using MailKit.Net.Smtp;
using MailKit.Security;

namespace NotificationService.Infrastructure.Email;

public static class MailtrapSmtpTransport
{
    public static bool HasCredentials(string? username, string? password) =>
        !string.IsNullOrWhiteSpace(username) && !string.IsNullOrWhiteSpace(password);

    public static bool HasPartialCredentials(string? username, string? password) =>
        string.IsNullOrWhiteSpace(username) != string.IsNullOrWhiteSpace(password);

    public static bool IsLocalSandbox(string? host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return false;
        }

        return host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
            || host.Equals("::1", StringComparison.OrdinalIgnoreCase)
            || host.Equals("mailtrap-local", StringComparison.OrdinalIgnoreCase);
    }

    public static async Task ConnectAsync(
        SmtpClient client,
        string host,
        int port,
        string? username,
        string? password,
        CancellationToken cancellationToken)
    {
        if (HasPartialCredentials(username, password))
        {
            throw new InvalidOperationException(
                "Mailtrap username and password must both be set, or both left empty for Mailtrap Local.");
        }

        if (HasCredentials(username, password))
        {
            await client.ConnectAsync(host, port, SecureSocketOptions.StartTls, cancellationToken);
            await client.AuthenticateAsync(username!, password!, cancellationToken);
            return;
        }

        if (IsLocalSandbox(host))
        {
            await client.ConnectAsync(host, port, SecureSocketOptions.None, cancellationToken);
            return;
        }

        throw new InvalidOperationException("Mailtrap username and password are required.");
    }
}
