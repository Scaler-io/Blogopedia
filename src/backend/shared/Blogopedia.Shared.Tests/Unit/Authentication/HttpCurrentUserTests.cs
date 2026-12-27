using System.Security.Claims;
using Blogopedia.Contracts.Constants;
using Blogopedia.Hosting;
using Microsoft.AspNetCore.Http;

namespace Blogopedia.Shared.Tests.Unit.Authentication;

[Trait("Category", "Unit")]
public sealed class HttpCurrentUserTests
{
    [Fact]
    public void ReadsSubjectTenantRolesAndPermissionsFromTheToken()
    {
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimNames.Subject, "user-1"),
                new Claim(ClaimNames.Tenant, Tenants.User),
                new Claim(ClaimNames.ClientId, Clients.UserSpa),
                new Claim(ClaimNames.Role, "USER"),
                new Claim(ClaimNames.Permission, Permissions.User.PostCreate),
                new Claim(ClaimNames.Permission, Permissions.User.CommentWrite)
            ],
            authenticationType: "Bearer");
        var accessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };

        var currentUser = new HttpCurrentUser(accessor);

        Assert.True(currentUser.IsAuthenticated);
        Assert.Equal("user-1", currentUser.Subject);
        Assert.Equal(Tenants.User, currentUser.Tenant);
        Assert.Equal(["USER"], currentUser.Roles);
        Assert.True(currentUser.HasPermission(Permissions.User.PostCreate));
        Assert.False(currentUser.HasPermission(Permissions.Admin.PostPublish));
    }
}
