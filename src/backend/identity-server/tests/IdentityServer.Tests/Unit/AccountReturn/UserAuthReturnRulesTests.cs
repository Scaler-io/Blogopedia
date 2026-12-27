using IdentityServer.Host.Services;

namespace IdentityServer.Tests.Unit.AccountReturn;

[Trait("Category", "Unit")]
public sealed class UserAuthReturnRulesTests
{
    [Theory]
    [InlineData("/user/account/register")]
    [InlineData("/user/account/confirm-email")]
    [InlineData("/user/account/manage")]
    public void UserAccountPaths_AreCaptured(string path)
    {
        Assert.True(UserAuthReturnRules.IsUserAccountPath(path));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/admin/account/manage")]
    [InlineData("/connect/authorize")]
    public void NonUserAccountPaths_AreIgnored(string path)
    {
        Assert.False(UserAuthReturnRules.IsUserAccountPath(path));
    }

    [Fact]
    public void UserManagePaths_AreDetected()
    {
        Assert.True(UserAuthReturnRules.IsUserManagePath("/user/account/manage/phone"));
        Assert.False(UserAuthReturnRules.IsUserManagePath("/admin/account/manage"));
    }
}
