namespace NotificationService.Tests.Unit.Email;

[Trait("Category", "Unit")]
public sealed class EmailTemplateAssetTests
{
    [Theory]
    [InlineData("admin-two-factor.html", "cid:two-factor-authentication.png", "[displayName]", "[code]", "[expiresInMinutes]")]
    [InlineData("admin-password-reset.html", "cid:forgot-password.png", "[displayName]", "[resetUrl]", "[expiresInMinutes]")]
    [InlineData("admin-security-code.html", "cid:authentication.png", "[displayName]", "[code]", "[purposeHeading]", "[purposeSummary]", "[purposeKicker]")]
    [InlineData("admin-security-changed.html", "cid:online-security.png", "[displayName]", "[changeHeading]", "[changeSummary]", "[occurredAtUtc]")]
    [InlineData("user-email-confirmation.html", "cid:authentication.png", "[displayName]", "[confirmationUrl]", "[expiresInMinutes]")]
    [InlineData("user-password-reset.html", "cid:forgot-password.png", "[displayName]", "[resetUrl]", "[expiresInMinutes]")]
    [InlineData("user-two-factor.html", "cid:two-factor-authentication.png", "[displayName]", "[code]", "[expiresInMinutes]")]
    [InlineData("user-security-code.html", "cid:authentication.png", "[displayName]", "[code]", "[purposeHeading]", "[purposeSummary]", "[purposeKicker]")]
    [InlineData("user-security-changed.html", "cid:online-security.png", "[displayName]", "[changeHeading]", "[changeSummary]", "[occurredAtUtc]")]
    public void HtmlTemplate_KeepsPlaceholdersAndThemeIllustration(
        string fileName,
        string illustration,
        params string[] placeholders)
    {
        var html = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Templates", fileName));

        Assert.Contains("Titillium Web", html, StringComparison.Ordinal);
        Assert.Contains("#1b7a4a", html, StringComparison.Ordinal);
        Assert.Contains("cid:brand-mark.png", html, StringComparison.Ordinal);
        Assert.Contains(illustration, html, StringComparison.Ordinal);
        foreach (var placeholder in placeholders)
        {
            Assert.Contains(placeholder, html, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("user-security-code-sms.txt", "[purposeLabel]", "[code]", "[expiresInMinutes]")]
    [InlineData("admin-security-code-sms.txt", "[purposeLabel]", "[code]", "[expiresInMinutes]")]
    public void SmsTemplate_KeepsPlaceholders(string fileName, params string[] placeholders)
    {
        var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Templates", fileName));
        foreach (var placeholder in placeholders)
        {
            Assert.Contains(placeholder, text, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("brand-mark.png")]
    [InlineData("two-factor-authentication.png")]
    [InlineData("forgot-password.png")]
    [InlineData("authentication.png")]
    [InlineData("online-security.png")]
    public void Illustration_IsCopiedBesideTheTemplates(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Templates", "illustrations", fileName);
        Assert.True(File.Exists(path), path);
        Assert.True(new FileInfo(path).Length > 0);
    }
}
