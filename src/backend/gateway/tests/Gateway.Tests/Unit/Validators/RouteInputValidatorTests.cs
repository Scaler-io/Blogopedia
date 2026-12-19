using Gateway.Api.Services.Routes;
using Gateway.Api.Validators.Routes;
using Yarp.ReverseProxy.Configuration;

namespace Gateway.Tests.Unit.Validators;

[Trait("Category", "Unit")]
public sealed class RouteInputValidatorTests
{
    private readonly RouteInputValidator _validator = new();

    [Fact]
    public void AcceptsAPublicRouteWithAKnownPolicy() =>
        Assert.True(_validator.Validate(Route()).IsValid);

    [Theory]
    [InlineData("/api/v1/gateway/apis")]
    [InlineData("/health")]
    [InlineData("/swagger/index.html")]
    [InlineData("/openapi/v1.json")]
    public void RejectsReservedGatewayPaths(string path)
    {
        var route = Route();
        route.Match = new RouteMatch { Path = path };

        Assert.Contains(_validator.Validate(route).Errors, error => error.ErrorMessage.Contains("reserved"));
    }

    [Fact]
    public void RejectsUnknownAuthorizationPolicies()
    {
        var route = Route();
        route.AuthorizationPolicy = "tenant:partner";

        Assert.Contains(_validator.Validate(route).Errors, error => error.PropertyName == nameof(RouteInput.AuthorizationPolicy));
    }

    [Fact]
    public void RejectsUnsupportedMethods()
    {
        var route = Route();
        route.Match = route.Match with { Methods = ["GET", "FETCH"] };

        Assert.Contains(_validator.Validate(route).Errors, error => error.ErrorMessage.Contains("FETCH"));
    }

    [Fact]
    public void RejectsATimeoutTogetherWithATimeoutPolicy()
    {
        var route = Route();
        route.Timeout = TimeSpan.FromSeconds(5);
        route.TimeoutPolicy = "short";

        Assert.Contains(_validator.Validate(route).Errors, error => error.ErrorMessage.Contains("either timeout or timeoutPolicy"));
    }

    [Fact]
    public void RejectsMetadataKeysReservedForGateway()
    {
        var route = Route();
        route.Metadata = new Dictionary<string, string> { ["blogopedia.apiId"] = Guid.NewGuid().ToString() };

        Assert.False(_validator.Validate(route).IsValid);
    }

    [Fact]
    public void RequiresAPathOrHost()
    {
        var route = Route();
        route.Match = new RouteMatch();

        Assert.Contains(_validator.Validate(route).Errors, error => error.ErrorMessage.Contains("path or at least one host"));
    }

    private static RouteInput Route() => new()
    {
        RouteId = "orders-get",
        ClusterId = "orders-cluster",
        Match = new RouteMatch { Path = "/api/v1/orders/{id}", Methods = ["GET"] },
        AuthorizationPolicy = "default"
    };
}
