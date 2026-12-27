using NotificationService.Infrastructure.Email;

namespace NotificationService.Tests.Unit.Email;

[Trait("Category", "Unit")]
public sealed class MailtrapSmtpTransportTests
{
    [Theory]
    [InlineData("mailtrap-local")]
    [InlineData("localhost")]
    [InlineData("127.0.0.1")]
    public void LocalSandboxHosts_AreRecognized(string host)
    {
        Assert.True(MailtrapSmtpTransport.IsLocalSandbox(host));
    }

    [Fact]
    public void CloudHost_IsNotALocalSandbox()
    {
        Assert.False(MailtrapSmtpTransport.IsLocalSandbox("sandbox.smtp.mailtrap.io"));
    }

    [Fact]
    public void PartialCredentials_AreRejected()
    {
        Assert.True(MailtrapSmtpTransport.HasPartialCredentials("user", ""));
        Assert.False(MailtrapSmtpTransport.HasCredentials("user", ""));
    }
}
