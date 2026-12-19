using Gateway.Api.Services.Apis;
using Gateway.Api.Validators.Apis;

namespace Gateway.Tests.Unit.Validators;

[Trait("Category", "Unit")]
public sealed class ApiInputValidatorTests
{
    private readonly ApiInputValidator _validator = new();

    [Fact]
    public void AcceptsAValidApi() =>
        Assert.True(_validator.Validate(Api()).IsValid);

    [Theory]
    [InlineData("Orders")]
    [InlineData("orders--api")]
    [InlineData("orders_api")]
    [InlineData("-orders")]
    public void RejectsSlugsThatAreNotLowercaseHyphenated(string slug)
    {
        var api = Api();
        api.Slug = slug;

        Assert.Contains(_validator.Validate(api).Errors, error => error.PropertyName == nameof(ApiInput.Slug));
    }

    [Theory]
    [InlineData("api/v1/orders")]
    [InlineData("/api/v1/{tenant}/orders")]
    [InlineData("/api/v1/gateway/orders")]
    public void RejectsInvalidOrReservedBasePaths(string basePath)
    {
        var api = Api();
        api.BasePath = basePath;

        Assert.Contains(_validator.Validate(api).Errors, error => error.PropertyName == nameof(ApiInput.BasePath));
    }

    [Theory]
    [InlineData("ftp://orders/openapi.json")]
    [InlineData("/openapi.json")]
    public void RejectsOpenApiUrlsThatAreNotAbsoluteHttp(string url)
    {
        var api = Api();
        api.OpenApiUrl = url;

        Assert.Contains(_validator.Validate(api).Errors, error => error.PropertyName == nameof(ApiInput.OpenApiUrl));
    }

    private static ApiInput Api() => new()
    {
        Name = "Orders",
        Slug = "orders-api",
        OpenApiUrl = "http://orders-service:8080/openapi/v1.json",
        BasePath = "/api/v1/orders"
    };
}
