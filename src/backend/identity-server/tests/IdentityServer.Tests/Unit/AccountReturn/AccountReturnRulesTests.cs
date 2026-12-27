using IdentityServer.Host.Services;

namespace IdentityServer.Tests.Unit.AccountReturn;

[Trait("Category", "Unit")]
public sealed class AccountReturnRulesTests
{
    [Theory]
    [InlineData("/")]
    [InlineData("/dashboard")]
    [InlineData("/admin/identity")]
    public void LocalReturnUrls_AreAccepted(string value)
    {
        Assert.True(AccountReturnRules.IsSafeLocalReturnUrl(value));
    }

    [Theory]
    [InlineData("//evil.example")]
    [InlineData("/\\evil")]
    [InlineData("https://localhost:4300/dashboard")]
    [InlineData("/admin/account/manage")]
    [InlineData("/user/account/manage/change-password")]
    public void UnsafeOrManageLocalReturnUrls_AreRejected(string value)
    {
        Assert.False(AccountReturnRules.IsSafeLocalReturnUrl(value));
    }

    [Fact]
    public void AbsoluteHttpOrigins_AreParsed()
    {
        Assert.True(AccountReturnRules.TryGetHttpOrigin("http://localhost:4300/posts?tab=drafts", out var origin));
        Assert.Equal("http://localhost:4300", origin);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("http://user:pass@localhost:4300/")]
    [InlineData("/dashboard")]
    public void NonHttpOrigins_AreRejected(string value)
    {
        Assert.False(AccountReturnRules.TryGetHttpOrigin(value, out _));
    }
}
