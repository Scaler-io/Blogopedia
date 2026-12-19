using Gateway.Api.Services.Authorization;
using Gateway.Api.Services.Import;
using Microsoft.OpenApi;

namespace Gateway.Tests.Unit.Import;

[Trait("Category", "Unit")]
public sealed class OpenApiRouteGeneratorTests
{
    private static readonly Uri SourceUrl = new("http://content-service:8080/openapi/v1.json");

    private const string Document = """
        {
          "openapi": "3.0.1",
          "info": { "title": "Content", "version": "v1", "description": "Posts and categories." },
          "paths": {
            "/api/v1/posts": {
              "get": { "operationId": "ListPosts", "responses": { "200": { "description": "OK" } } },
              "post": { "operationId": "CreatePost", "responses": { "201": { "description": "Created" } } }
            },
            "/api/v1/posts/{id}": { "get": { "operationId": "GetPost", "responses": { "200": { "description": "OK" } } } },
            "/api/v1/public/feed": { "get": { "security": [], "responses": { "200": { "description": "OK" } } } },
            "/api/v1/admin/posts": { "get": { "responses": { "200": { "description": "OK" } } } },
            "/health": { "get": { "responses": { "200": { "description": "OK" } } } },
            "/internal/reindex": { "post": { "responses": { "202": { "description": "Accepted" } } } }
          }
        }
        """;

    [Fact]
    public void OperationMode_CreatesOneRoutePerOperationUnderThePublicPrefix()
    {
        var draft = Generate(new ImportPreviewInput { Name = "Content Service", PathPrefix = "/api/v1/content" });

        Assert.Equal(5, draft.Routes.Count);
        var create = Assert.Single(draft.Routes, route => route.RouteId == "content-service-post-api-v1-posts");
        Assert.Equal("/api/v1/content/posts", create.Match.Path);
        Assert.Equal(["POST"], create.Match.Methods);
        Assert.Equal("content-service-cluster", create.ClusterId);
        Assert.Equal("CreatePost", create.Metadata![OpenApiRouteGenerator.OperationIdMetadata]);
        var transform = Assert.Single(create.Transforms!);
        Assert.Equal("/api/v1/posts", transform[OpenApiRouteGenerator.PathPatternTransform]);
    }

    [Fact]
    public void OperationMode_KeepsRouteParametersInThePathPattern()
    {
        var draft = Generate(new ImportPreviewInput { Name = "Content", PathPrefix = "/api/v1/content" });

        var route = Assert.Single(draft.Routes, route => route.Match.Path == "/api/v1/content/posts/{id}");
        Assert.Equal("/api/v1/posts/{id}", Assert.Single(route.Transforms!)[OpenApiRouteGenerator.PathPatternTransform]);
    }

    [Fact]
    public void OperationMode_SuggestsAnonymousAdminAndDefaultPolicies()
    {
        var draft = Generate(new ImportPreviewInput { Name = "Content" });

        Assert.Equal(GatewayPolicyName.Anonymous, PolicyFor(draft, "/api/v1/public/feed"));
        Assert.Equal("tenant:admin", PolicyFor(draft, "/api/v1/admin/posts"));
        Assert.Equal(GatewayPolicyName.Default, PolicyFor(draft, "/api/v1/posts/{id}"));
    }

    [Fact]
    public void OperationMode_UsesTheRequestedDefaultPolicy()
    {
        var draft = Generate(new ImportPreviewInput { Name = "Content", DefaultAuthPolicy = " tenant:user " });

        Assert.Equal("tenant:user", PolicyFor(draft, "/api/v1/posts/{id}"));
        Assert.Equal(GatewayPolicyName.Anonymous, PolicyFor(draft, "/api/v1/public/feed"));
    }

    [Fact]
    public void WithoutPrefix_KeepsUpstreamPathsAndAddsNoTransform()
    {
        var draft = Generate(new ImportPreviewInput { Name = "Content" });

        var route = Assert.Single(draft.Routes, route => route.Match.Path == "/api/v1/posts/{id}");
        Assert.Null(route.Transforms);
        Assert.Equal("/api/v1", draft.Api.BasePath);
    }

    [Fact]
    public void SkipsHealthAndInternalPathsWithWarnings()
    {
        var draft = Generate(new ImportPreviewInput { Name = "Content" });

        Assert.DoesNotContain(draft.Routes, route => route.Match.Path!.Contains("health") || route.Match.Path!.Contains("internal"));
        Assert.Contains(draft.Warnings, warning => warning.Contains("/health"));
        Assert.Contains(draft.Warnings, warning => warning.Contains("/internal/reindex"));
    }

    [Fact]
    public void PrefixMode_CreatesOneCatchAllRouteAndWarnsAboutAnonymousOperations()
    {
        var draft = Generate(new ImportPreviewInput { Name = "Content", RouteMode = RouteMode.Prefix, PathPrefix = "/api/v1/content" });

        var route = Assert.Single(draft.Routes);
        Assert.Equal("content-all", route.RouteId);
        Assert.Equal("/api/v1/content/{**catch-all}", route.Match.Path);
        Assert.Null(route.Match.Methods);
        Assert.Equal(GatewayPolicyName.Default, route.AuthorizationPolicy);
        Assert.Equal("/api/v1/{**catch-all}", Assert.Single(route.Transforms!)[OpenApiRouteGenerator.PathPatternTransform]);
        Assert.Contains(draft.Warnings, warning => warning.Contains("anonymous"));
    }

    [Fact]
    public void DraftsApiAndClusterFromTheDocumentAndSourceHost()
    {
        var draft = Generate(new ImportPreviewInput { Name = "Content Service" });

        Assert.Equal("content-service", draft.Api.Slug);
        Assert.Equal("Posts and categories.", draft.Api.Description);
        Assert.Equal(SourceUrl.ToString(), draft.Api.OpenApiUrl);
        Assert.True(draft.Api.SubscriptionRequired);
        var destination = Assert.Single(draft.Cluster.Destinations);
        Assert.Equal("http://content-service:8080/", destination.Address);
        Assert.False(draft.Cluster.HealthCheck!.Active!.Enabled);
        Assert.True(draft.Cluster.HealthCheck.Passive!.Enabled);
    }

    [Fact]
    public void UsesTheFirstAbsoluteServerUrlAsDestinationAndBasePath()
    {
        const string withServer = """
            {
              "openapi": "3.0.1",
              "info": { "title": "Media", "version": "v1" },
              "servers": [ { "url": "http://media-service:8080/media" } ],
              "paths": {
                "/files": { "get": { "responses": { "200": { "description": "OK" } } } },
                "/folders": { "get": { "responses": { "200": { "description": "OK" } } } }
              }
            }
            """;

        var draft = OpenApiRouteGenerator.Generate(Parse(withServer), SourceUrl, new ImportPreviewInput { Name = "Media", PathPrefix = "/api/v1/media" });

        Assert.Equal("http://media-service:8080/", Assert.Single(draft.Cluster.Destinations).Address);
        var route = Assert.Single(draft.Routes, route => route.Match.Path == "/api/v1/media/files");
        Assert.Equal("/media/files", Assert.Single(route.Transforms!)[OpenApiRouteGenerator.PathPatternTransform]);
    }

    [Fact]
    public void SingleOperation_MapsTheWholeUpstreamPathToThePublicPrefix()
    {
        const string single = """
            {
              "openapi": "3.0.1",
              "info": { "title": "Status", "version": "v1" },
              "paths": { "/api/status": { "get": { "responses": { "200": { "description": "OK" } } } } }
            }
            """;

        var draft = OpenApiRouteGenerator.Generate(Parse(single), SourceUrl, new ImportPreviewInput { Name = "Status", PathPrefix = "/api/v1/status" });

        var route = Assert.Single(draft.Routes);
        Assert.Equal("/api/v1/status", route.Match.Path);
        Assert.Equal("/api/status", Assert.Single(route.Transforms!)[OpenApiRouteGenerator.PathPatternTransform]);
    }

    [Theory]
    [InlineData("Content Service", "content-service")]
    [InlineData("  Orders & Billing API ", "orders-billing-api")]
    [InlineData("--v2--", "v2")]
    public void Slugify_ProducesLowercaseHyphenatedSlugs(string value, string expected) =>
        Assert.Equal(expected, OpenApiRouteGenerator.Slugify(value));

    [Fact]
    public void RouteKey_IgnoresCaseAndMethodOrder() =>
        Assert.Equal(
            OpenApiRouteGenerator.RouteKey("/API/Posts", ["post", "GET"]),
            OpenApiRouteGenerator.RouteKey("/api/posts", ["GET", "POST"]));

    private static ImportDraftModel Generate(ImportPreviewInput input) =>
        OpenApiRouteGenerator.Generate(Parse(Document), SourceUrl, input);

    private static string? PolicyFor(ImportDraftModel draft, string path) =>
        Assert.Single(draft.Routes, route => route.Match.Path == path).AuthorizationPolicy;

    private static OpenApiDocument Parse(string json) =>
        OpenApiDocument.Parse(json, "json").Document ?? throw new InvalidOperationException("Test document did not parse.");
}
