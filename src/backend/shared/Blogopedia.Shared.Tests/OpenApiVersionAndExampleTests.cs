using System.Net;
using System.Text.Json;
using Blogopedia.Contracts.Http;
using Blogopedia.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Blogopedia.Shared.Tests;

public sealed class OpenApiVersionAndExampleTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public OpenApiVersionAndExampleTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("OpenApi:Versions:0", "v1");
            builder.UseSetting("OpenApi:Versions:1", "v2");
            builder.ConfigureServices(services =>
            {
                services.AddControllers().AddApplicationPart(typeof(SampleV1Controller).Assembly);
                services.AddBlogopediaOpenApiExamples(typeof(SampleV1Controller).Assembly);
            });
        });
    }

    [Fact]
    public async Task VersionedDocuments_SplitApiPathsAndKeepExamples()
    {
        using var client = _factory.CreateClient();

        var swagger = await client.GetAsync("/swagger/index.html");
        var v1 = await client.GetAsync("/openapi/v1.json");
        var v2 = await client.GetAsync("/openapi/v2.json");

        Assert.Equal(HttpStatusCode.OK, swagger.StatusCode);
        Assert.Equal(HttpStatusCode.OK, v1.StatusCode);
        Assert.Equal(HttpStatusCode.OK, v2.StatusCode);

        using var v1Document = JsonDocument.Parse(await v1.Content.ReadAsStringAsync());
        using var v2Document = JsonDocument.Parse(await v2.Content.ReadAsStringAsync());

        var v1Paths = v1Document.RootElement.GetProperty("paths");
        var v2Paths = v2Document.RootElement.GetProperty("paths");

        Assert.True(v1Paths.TryGetProperty("/api/v1/samples", out var v1Sample));
        Assert.False(v1Paths.TryGetProperty("/api/v2/samples", out _));
        Assert.True(v2Paths.TryGetProperty("/api/v2/samples", out var v2Sample));
        Assert.False(v2Paths.TryGetProperty("/api/v1/samples", out _));

        var get = v1Sample.GetProperty("get");
        var parameters = get.GetProperty("parameters").EnumerateArray().Select(parameter => parameter.GetProperty("name").GetString()).ToArray();
        Assert.Contains("X-Correlation-Id", parameters);
        Assert.Contains("X-Sample", parameters);

        var okExample = get.GetProperty("responses").GetProperty("200").GetProperty("content").GetProperty("application/json").GetProperty("example");
        Assert.Equal("sample-v1", okExample.GetProperty("name").GetString());

        var notFoundExample = get.GetProperty("responses").GetProperty("404").GetProperty("content").GetProperty("application/json").GetProperty("example");
        Assert.Equal("not_found", notFoundExample.GetProperty("code").GetString());

        var post = v1Sample.GetProperty("post");
        var requestExample = post.GetProperty("requestBody").GetProperty("content").GetProperty("application/json").GetProperty("example");
        Assert.Equal("created-v1", requestExample.GetProperty("name").GetString());

        var v2Get = v2Sample.GetProperty("get");
        var v2Example = v2Get.GetProperty("responses").GetProperty("200").GetProperty("content").GetProperty("application/json").GetProperty("example");
        Assert.Equal("sample-v2", v2Example.GetProperty("name").GetString());
        Assert.Equal("v2", v2Document.RootElement.GetProperty("info").GetProperty("version").GetString());
    }
}

public sealed class SampleResponse
{
    public string Name { get; set; } = string.Empty;
}

public sealed class SampleRequest
{
    public string Name { get; set; } = string.Empty;
}

public sealed class SampleV1ResponseExample : IOpenApiExample<SampleResponse>
{
    public SampleResponse GetExample() => new() { Name = "sample-v1" };
}

public sealed class SampleV1RequestExample : IOpenApiExample<SampleRequest>
{
    public SampleRequest GetExample() => new() { Name = "created-v1" };
}

public sealed class SampleV2ResponseExample : IOpenApiExample<SampleResponse>
{
    public SampleResponse GetExample() => new() { Name = "sample-v2" };
}

[ApiController]
[Route("api/v1/samples")]
public sealed class SampleV1Controller : ControllerBase
{
    [HttpGet]
    [OpenApiHeader("X-Sample", "Sample header used by the owning API.")]
    [ProducesResponseType(typeof(SampleResponse), StatusCodes.Status200OK)]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(SampleV1ResponseExample))]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public ActionResult<SampleResponse> Get() => Ok(new SampleResponse { Name = "sample-v1" });

    [HttpPost]
    [OpenApiRequestExample(typeof(SampleV1RequestExample))]
    [ProducesResponseType(typeof(SampleResponse), StatusCodes.Status200OK)]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(SampleV1ResponseExample))]
    public ActionResult<SampleResponse> Create([FromBody] SampleRequest request) => Ok(new SampleResponse { Name = request.Name });
}

[ApiController]
[Route("api/v2/samples")]
public sealed class SampleV2Controller : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(SampleResponse), StatusCodes.Status200OK)]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(SampleV2ResponseExample))]
    public ActionResult<SampleResponse> Get() => Ok(new SampleResponse { Name = "sample-v2" });
}
