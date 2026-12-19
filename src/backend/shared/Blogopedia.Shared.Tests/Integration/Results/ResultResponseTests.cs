using System.Net;
using System.Text.Json;
using Blogopedia.Contracts.Http;
using Blogopedia.Hosting;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Blogopedia.Shared.Tests.Integration.Results;

[Trait("Category", "Integration")]
public sealed class ResultResponseTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ResultResponseTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureServices(services =>
                services.AddControllers().AddApplicationPart(typeof(ResultSamplesController).Assembly));
        });
    }

    [Fact]
    public async Task Success_result_returns_ok_body()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/result-samples/ok");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("post-1", body.RootElement.GetProperty("id").GetString());
    }

    [Fact]
    public async Task Created_result_returns_created_with_location()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsync("/api/v1/result-samples", content: null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.EndsWith("/api/v1/result-samples/post-1", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Empty_success_result_returns_no_content()
    {
        using var client = _factory.CreateClient();

        var response = await client.DeleteAsync("/api/v1/result-samples/post-1");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/result-samples/not-found", HttpStatusCode.NotFound, ErrorCodes.NotFound, "Post was not found.")]
    [InlineData("/api/v1/result-samples/conflict", HttpStatusCode.Conflict, "post_already_published", "Post is already published.")]
    [InlineData("/api/v1/result-samples/api-exception", HttpStatusCode.Forbidden, ErrorCodes.Forbidden, "The caller is not allowed to perform this action.")]
    [InlineData("/api/v1/result-samples/unhandled", HttpStatusCode.InternalServerError, ErrorCodes.InternalError, "An unexpected error occurred.")]
    public async Task Failures_return_blogopedia_error_envelope(string path, HttpStatusCode status, string code, string message)
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(path);

        Assert.Equal(status, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.False(string.IsNullOrWhiteSpace(body.RootElement.GetProperty("traceId").GetString()));
        Assert.Equal(code, body.RootElement.GetProperty("code").GetString());
        Assert.Equal(message, body.RootElement.GetProperty("message").GetString());
        Assert.Equal(0, body.RootElement.GetProperty("details").GetArrayLength());
    }

    [Fact]
    public async Task Validation_exception_returns_422_with_field_details()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/result-samples/invalid");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.ValidationFailed, body.RootElement.GetProperty("code").GetString());

        var detail = Assert.Single(body.RootElement.GetProperty("details").EnumerateArray());
        Assert.Equal("author.displayName", detail.GetProperty("field").GetString());
        Assert.Equal("Display name is required.", detail.GetProperty("issue").GetString());
    }
}

public sealed class ResultSampleResponse
{
    public string Id { get; set; } = string.Empty;
}

[ApiController]
[Route("api/v1/result-samples")]
public sealed class ResultSamplesController : ControllerBase
{
    private static readonly ResultSampleResponse Sample = new() { Id = "post-1" };

    [HttpGet("ok")]
    public IActionResult GetOk() => this.OkOrFailure(Result<ResultSampleResponse>.Success(Sample));

    [HttpGet("{id}")]
    public IActionResult GetById(string id) => this.OkOrFailure(Result<ResultSampleResponse>.Success(new ResultSampleResponse { Id = id }));

    [HttpPost]
    public IActionResult Create() =>
        this.CreatedOrFailure(Result<ResultSampleResponse>.Success(Sample), nameof(GetById), sample => new { id = sample.Id });

    [HttpDelete("{id}")]
    public IActionResult Delete(string id) => this.NoContentOrFailure(Result.Success());

    [HttpGet("not-found")]
    public IActionResult GetNotFound() =>
        this.OkOrFailure(Result<ResultSampleResponse>.Failure(ApiError.NotFound("Post was not found.")));

    [HttpGet("conflict")]
    public IActionResult GetConflict() =>
        this.NoContentOrFailure(Result.Failure(ApiError.Conflict("Post is already published.", "post_already_published")));

    [HttpGet("api-exception")]
    public IActionResult ThrowApiException() => throw new ApiException(ApiError.Forbidden());

    [HttpGet("invalid")]
    public IActionResult ThrowValidation() =>
        throw new ValidationException([new ValidationFailure("Author.DisplayName", "Display name is required.")]);

    [HttpGet("unhandled")]
    public IActionResult ThrowUnhandled() => throw new InvalidOperationException("Database password leaked in message.");
}
