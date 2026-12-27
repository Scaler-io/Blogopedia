# Blogopedia backend reference

Groceteria-style hosts on Blogopedia layers. Copy the thin-host shape. Keep Blogopedia contracts, stores, and shared projects.

## Shared map

| Groceteria source | Blogopedia home | Owns |
|---|---|---|
| `Groceteria.Shared` | `Blogopedia.Contracts` | Error envelope, paging, tenants, roles, permissions, clients, scopes, claims, header names, later event names |
| `Groceteria.Infrastructure` logger | `Blogopedia.Observability` | Serilog, enrichers, console sink, optional Elasticsearch sink, OpenTelemetry tracing to Jaeger, `Here()`, `MethodEntered()`, `MethodExited()` |
| Per-host Swagger, versioning, and middleware copies | `Blogopedia.Hosting` | `AddBlogopediaHost`, `UseBlogopediaHost`, worker host setup, Asp.Versioning registration, OpenAPI/Swagger UI, header attributes, example plumbing, `/health`, domain-API JWT policies, machine-token internals, client-credentials handler, Redis cache registration |

Do not create `Blogopedia.Shared` or `Blogopedia.Infrastructure`.

## HTTP host `Program.cs`

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.AddBlogopediaHost();
builder.Services.AddContentServices(builder.Configuration);

var app = builder.Build();
app.UseBlogopediaHost();
app.Run();
```

`AddBlogopediaHost` / `UseBlogopediaHost` are the shared Hosting entry points. Service DI registers only that host.

Identity Server uses the same thin shape. It calls shared logging, correlation, health, and exception handling. It does not host Gateway `/api/v1` product APIs.

## Domain-service platform kit (F01)

Gateway and Identity Server keep their own authentication. A domain API opts in when it exposes endpoints:

```csharp
builder.AddBlogopediaHost();
builder.Services.AddBlogopediaDomainApiAuthentication(builder.Configuration);
builder.Services.AddBlogopediaClientCredentials(builder.Configuration);
builder.Services.AddBlogopediaRedisCache(builder.Configuration); // only services that cache
```

A worker that calls an internal API opts in with:

```csharp
builder.AddBlogopediaWorkerHost();
builder.Services.AddBlogopediaClientCredentials(builder.Configuration);
builder.Services.AddHttpClient<IContentClient, ContentClient>()
    .AddBlogopediaMachineToken(Scopes.ContentInternal);
```

- Public `/api/v1/**` validates audience `blogopedia-api` and uses `[Authorize(Policy = "tenant:user|perm:post:create")]`.
- Internal `/internal/v1/**` accepts machine tokens only. User tokens are rejected. Use `[Authorize(Policy = "scope:content.internal|client:svc-comments")]` or `InternalApiPolicyName.For(...)`.
- Inject `ICurrentUser` for `sub`, tenant, roles, and permissions. Do not trust Gateway identity headers as the authorization source.
- Config sections: `Blogopedia:Authentication`, `Blogopedia:ClientCredentials`, `Blogopedia:Redis`. Redis can also read `REDIS_HOST`, `REDIS_PORT`, and `REDIS_PASSWORD`.

## Worker `Program.cs`

```csharp
var builder = Host.CreateApplicationBuilder(args);

builder.AddBlogopediaWorkerHost();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
```

## Domain service folders

Reserved layer folders, grouped by feature inside. Example for Content Service and the `Posts` feature:

```text
services/content-service/
  src/
    ContentService.Api/
      Controllers/V1/PostsController.cs
      Contracts/V1/Posts/CreatePostRequest.cs
      Contracts/V1/Posts/PostResponse.cs
      Mapping/V1/PostsContractProfile.cs
      OpenApi/Examples/V1/Posts/CreatePostRequestExample.cs
      OpenApi/Examples/V1/Posts/PostResponseExample.cs
      Middleware/
      ContentApiServiceCollectionExtensions.cs
      Program.cs
    ContentService.Application/
      Abstractions/Posts/IPostService.cs
      Abstractions/Posts/IPostRepository.cs
      Abstractions/Posts/CreatePostInput.cs
      Abstractions/Posts/PostModel.cs
      Services/Posts/PostService.cs
      Validators/Posts/CreatePostInputValidator.cs
      Mapping/Posts/PostsProfile.cs
      Errors/Posts/PostErrors.cs
      Options/
    ContentService.Domain/
      Entities/Posts/Post.cs
      Enums/Posts/PostStatus.cs
      Events/Posts/
    ContentService.Infrastructure/
      Persistence/ContentDbContext.cs
      Persistence/Configurations/Posts/PostConfiguration.cs
      Persistence/Repositories/Posts/PostRepository.cs
      Persistence/Migrations/
      Messaging/Posts/
      Caching/
      Hosting/
      ContentInfrastructureServiceCollectionExtensions.cs
  tests/
    ContentService.Tests/
      Unit/Posts/PostServiceTests.cs
      Unit/Posts/CreatePostInputValidatorTests.cs
      Unit/Mapping/MappingConfigurationTests.cs
      Integration/Posts/PostRepositoryTests.cs
      Integration/Posts/PostsControllerV1Tests.cs
      E2E/Posts/PublishPostFlowTests.cs
      Fixtures/ContentApiFactory.cs
      Fixtures/Fakes/FakePostRepository.cs
```

Folder roles:

- `Api/Controllers/V{n}` — light controllers for that API version only
- `Api/Contracts/V{n}/<Feature>` — HTTP request and response contracts for that version
- `Api/Mapping/V{n}` — AutoMapper profiles between contracts and application models
- `Api/OpenApi/Examples/V{n}/<Feature>` — this service's Swagger request and response examples
- `Application/Abstractions/<Feature>` — service and repository interfaces, application input and output models
- `Application/Services/<Feature>` — application services
- `Application/Validators/<Feature>` — FluentValidation validators for application inputs
- `Application/Mapping/<Feature>` — AutoMapper profiles between entities and application models
- `Application/Errors/<Feature>` — the feature's `ApiError` catalog
- `Application/Options` — service options
- `Domain/Entities/<Feature>` — entities and value objects
- `Domain/Enums/<Feature>` — statuses and closed catalogs
- `Domain/Events/<Feature>` — domain events
- `Infrastructure/Persistence` — DbContext or client, plus `Repositories/<Feature>`, `Configurations/<Feature>`, and `Migrations`
- `Infrastructure/Messaging/<Feature>` — consumers and publishers
- `Infrastructure/Caching` — cache adapters
- `Infrastructure/Hosting` — hosted services

Do not leave interfaces, services, or entities on a project root.

## Templates

These templates show the expected shape. Copy the shape, not the names.

### Light versioned controller

```csharp
using Asp.Versioning;
using AutoMapper;
using Blogopedia.Contracts.Http;
using Blogopedia.Hosting;
using ContentService.Api.Contracts.V1.Posts;
using ContentService.Api.OpenApi.Examples.V1.Posts;
using ContentService.Application.Abstractions.Posts;
using Microsoft.AspNetCore.Mvc;

namespace ContentService.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/content/posts")]
public sealed class PostsController(IPostService postService, IMapper mapper) : ControllerBase
{
    [HttpGet("{id:guid}")]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(PostResponseExample))]
    [ProducesResponseType(typeof(PostResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await postService.GetByIdAsync(id, cancellationToken);
        return this.OkOrFailure(result.Map(post => mapper.Map<PostResponse>(post)));
    }

    [HttpPost]
    [OpenApiRequestExample(typeof(CreatePostRequestExample))]
    [OpenApiResponseExample(StatusCodes.Status201Created, typeof(PostResponseExample))]
    [ProducesResponseType(typeof(PostResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(CreatePostRequest request, CancellationToken cancellationToken)
    {
        var result = await postService.CreateAsync(mapper.Map<CreatePostInput>(request), cancellationToken);
        return this.CreatedOrFailure(
            result.Map(post => mapper.Map<PostResponse>(post)),
            nameof(GetById),
            post => new { id = post.Id, version = "1" });
    }
}
```

`OkOrFailure`, `CreatedOrFailure`, and `NoContentOrFailure` come from `Blogopedia.Hosting`. They return the success body, or the Blogopedia error envelope with the status for the `ApiError` type. Action names drop the `Async` suffix so `CreatedAtAction` resolves. Authorization attributes use policies and permissions from `Blogopedia.Contracts`. When an action reads a header, add `[OpenApiHeader(HeaderNames.X, "description", required: true)]`.

### Application service

```csharp
using AutoMapper;
using Blogopedia.Observability;
using ContentService.Application.Abstractions.Posts;
using ContentService.Domain.Entities.Posts;
using FluentValidation;
using Serilog;

namespace ContentService.Application.Services.Posts;

public sealed class PostService(
    IPostRepository postRepository,
    IValidator<CreatePostInput> createValidator,
    IMapper mapper,
    ILogger logger) : IPostService
{
    public async Task<Result<PostModel>> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var post = await postRepository.GetByIdAsync(id, cancellationToken);
            if (post is null)
            {
                logger.Here().Information("Post {PostId} was not found", id);
                return Result<PostModel>.Failure(PostErrors.NotFound(id));
            }

            return Result<PostModel>.Success(mapper.Map<PostModel>(post));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<Result<PostModel>> CreateAsync(CreatePostInput input, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            await createValidator.ValidateAndThrowAsync(input, cancellationToken);

            var post = Post.CreateDraft(input.AuthorId, input.Title, input.Body);
            await postRepository.AddAsync(post, cancellationToken);

            logger.Here().Information("Created draft post {PostId}", post.Id);
            return Result<PostModel>.Success(mapper.Map<PostModel>(post));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }
}
```

Add `using Blogopedia.Contracts.Http;` and `using ContentService.Application.Errors.Posts;` for `Result<T>` and the catalog.

### Feature error catalog

```csharp
using Blogopedia.Contracts.Http;

namespace ContentService.Application.Errors.Posts;

public static class PostErrors
{
    public const string AlreadyPublishedCode = "post_already_published";

    public static ApiError NotFound(Guid id) => ApiError.NotFound($"Post {id} was not found.");

    public static ApiError AlreadyPublished() => ApiError.Conflict("The post is already published.", AlreadyPublishedCode);
}
```

Shared codes and default messages come from `ApiError` and `ErrorCodes`. A catalog adds only that feature's codes and messages. Use `throw new ApiException(PostErrors.AlreadyPublished())` only where a `Result` cannot be returned.

### Repository

```csharp
using ContentService.Application.Abstractions.Posts;
using ContentService.Domain.Entities.Posts;
using Microsoft.EntityFrameworkCore;

namespace ContentService.Infrastructure.Persistence.Repositories.Posts;

public sealed class PostRepository(ContentDbContext dbContext) : IPostRepository
{
    public Task<Post?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Posts.FirstOrDefaultAsync(post => post.Id == id, cancellationToken);

    public async Task AddAsync(Post post, CancellationToken cancellationToken)
    {
        dbContext.Posts.Add(post);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
```

### Validator

```csharp
using ContentService.Application.Abstractions.Posts;
using FluentValidation;

namespace ContentService.Application.Validators.Posts;

public sealed class CreatePostInputValidator : AbstractValidator<CreatePostInput>
{
    public CreatePostInputValidator()
    {
        RuleFor(input => input.Title).NotEmpty().MaximumLength(200);
        RuleFor(input => input.Body).NotEmpty();
    }
}
```

### Mapping profiles

```csharp
namespace ContentService.Api.Mapping.V1;

public sealed class PostsContractProfile : Profile
{
    public PostsContractProfile()
    {
        CreateMap<CreatePostRequest, CreatePostInput>();
        CreateMap<PostModel, PostResponse>();
    }
}
```

```csharp
namespace ContentService.Application.Mapping.Posts;

public sealed class PostsProfile : Profile
{
    public PostsProfile()
    {
        CreateMap<Post, PostModel>();
    }
}
```

### Swagger example in the service

```csharp
using Blogopedia.Hosting;
using ContentService.Api.Contracts.V1.Posts;

namespace ContentService.Api.OpenApi.Examples.V1.Posts;

public sealed class CreatePostRequestExample : IOpenApiExample<CreatePostRequest>
{
    public CreatePostRequest GetExample() => new()
    {
        Title = "Getting started with Blogopedia",
        Body = "Write your first post in minutes."
    };
}
```

Examples have a parameterless constructor and return realistic data. The Hosting catalog scans the Api assembly, so examples must live in the Api project.

### Unit test

```csharp
namespace ContentService.Tests.Unit.Posts;

[Trait("Category", "Unit")]
public sealed class PostServiceTests
{
    [Fact]
    public async Task CreateAsync_with_empty_title_throws_validation_exception()
    {
        var service = PostServiceBuilder.Create().WithRepository(new FakePostRepository()).Build();

        await Assert.ThrowsAsync<ValidationException>(
            () => service.CreateAsync(new CreatePostInput { Title = "", Body = "Body" }, CancellationToken.None));
    }
}
```

## Test folders

Each service keeps one `tests/<Name>.Tests` project referenced by the solution.

| Folder | Covers | Trait |
|---|---|---|
| `Unit/<Feature>` | Business logic: services with fakes, validators, domain entities, AutoMapper `AssertConfigurationIsValid()` | `Category=Unit` |
| `Integration/<Feature>` | Repositories against a real store, API through `WebApplicationFactory<Program>`: versioned routes, envelope, auth, Swagger documents | `Category=Integration` |
| `E2E/<Feature>` | Flows through Gateway against the compose stack | `Category=E2E` |
| `Fixtures` | Web application factories, fakes, builders | none |

Namespaces match the folder, for example `ContentService.Tests.Unit.Posts`. CI runs `dotnet test ... --filter "Category!=E2E"` unless the stack is up.

## Service DI

Keep service wiring in the owning host. Domain services use one DI extension at the Api root and one at the Infrastructure root.

```csharp
namespace ContentService.Api;

public static class ContentApiServiceCollectionExtensions
{
    public static IServiceCollection AddContentServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddContentInfrastructure(configuration);
        services.AddScoped<IPostService, PostService>();
        services.AddValidatorsFromAssemblyContaining<CreatePostInputValidator>();
        services.AddAutoMapper(
            config => config.LicenseKey = configuration["AutoMapper:LicenseKey"],
            typeof(PostsProfile).Assembly,
            typeof(PostsContractProfile).Assembly);
        return services;
    }
}
```

`AddContentInfrastructure` registers the DbContext or store clients, repositories, consumers, caches, and hosted services.

Register:

- Controllers or endpoint maps owned by that service
- Application services, validators, and AutoMapper profiles
- Repositories, store, cache, and broker options for that service only

Do not register a second Serilog logger, Swagger generator, API versioning setup, correlation middleware, or exception middleware.

## API versioning

Hosting registers Asp.Versioning once for every HTTP host:

```csharp
services
    .AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1, 0);
        options.ReportApiVersions = true;
        options.ApiVersionReader = new UrlSegmentApiVersionReader();
    })
    .AddMvc()
    .AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'VVV";
        options.SubstituteApiVersionInUrl = true;
    });
```

`SubstituteApiVersionInUrl` makes ApiExplorer report `api/v1/...`, so the existing `ApiVersions.MatchesPath` filter keeps building one OpenAPI document per version. Controllers only add `[ApiVersion]` and the `api/v{version:apiVersion}/...` route.

To add v2: add `ApiVersions.V2` in Contracts, list `v2` in `OpenApi:Versions`, and create `Controllers/V2`, `Contracts/V2`, `Mapping/V2`, and `OpenApi/Examples/V2`. Leave V1 untouched.

## Shared pipeline

HTTP hosts, through Hosting:

1. Correlation
2. Request logging
3. Exception middleware that writes the Blogopedia error envelope. `ApiException` uses the status for its `ApiError` type. `FluentValidation.ValidationException` becomes `422` with `ErrorCodes.ValidationFailed` and camelCase field `details`. Anything else becomes `500` with `internal_error`, and the exception message appears only in Development.
4. HTTPS, auth, controllers or YARP as the host requires
5. `/health`
6. Development OpenAPI documents and Swagger UI at `/swagger` for Gateway and domain APIs. Each configured API version gets its own `/openapi/{version}.json` document.

Public URLs keep the plan's `/api/v1/<service>/...` shape. Asp.Versioning reads the version from that URL segment. Later versions use `/api/v2/...` with controllers in `Controllers/V2`.

## Shared config keys

Each host keeps its own `appsettings.json` and uses the same keys:

- `Observability:ApplicationName`
- `Observability:Console` template and level
- `Observability:Elasticsearch:Enabled`
- `Observability:Elasticsearch:Uri`
- `Observability:Elasticsearch:IndexPattern`
- `Observability:Elasticsearch:AutoRegisterTemplate`
- `Observability:OpenTelemetry:Enabled`
- `Observability:OpenTelemetry:ServiceName`
- `Observability:OpenTelemetry:InstrumentAspNetCore`
- `Observability:OpenTelemetry:InstrumentHttpClient`
- `Observability:OpenTelemetry:Jaeger:Endpoint`
- `Observability:OpenTelemetry:Jaeger:Protocol`
- `OpenApi:Title`
- `OpenApi:Enabled`
- `OpenApi:Versions`
- `OpenApi:Description`
- `OpenApi:PersistAuthorization`

Defaults belong in Hosting/Observability so a missing section still starts the process. Elasticsearch and OpenTelemetry are optional for local `dotnet run`. Each host enables tracing in its own `Observability:OpenTelemetry` block.

## Error envelope

```json
{
  "traceId": "string",
  "code": "string",
  "message": "string",
  "details": [{ "field": "string", "issue": "string" }]
}
```

`Blogopedia.Contracts.Http.ErrorResponse` is this body. Services never build it. They return `Result.Failure(ApiError)` or throw `ApiException`, and Hosting writes the envelope:

| `ApiErrorType` | Status | Default code |
|---|---|---|
| `BadRequest` | 400 | `bad_request` |
| `Unauthorized` | 401 | `unauthorized` |
| `Forbidden` | 403 | `forbidden` |
| `NotFound` | 404 | `not_found` |
| `Conflict` | 409 | `conflict` |
| `Validation` | 422 | `validation_failed` |
| `Internal` | 500 | `internal_error` |

Paging query: `page`, `pageSize`, `sort`. Max `pageSize` is 50.

Paged response: `items`, `page`, `pageSize`, `totalCount`.

## Do not copy from Groceteria

- Duplicated Swagger, middleware, or `LoggerConfig` files in each host
- Newtonsoft as the default serializer
- Per-host Asp.Versioning setup or `v1.0` in URLs. Versioning is registered once in Hosting and URLs stay `/api/v1`
- Single-project APIs in place of Api / Application / Domain / Infrastructure
- SQL Server identity stores
- Ocelot gateway
- Groceteria `ApiResponse` envelopes
- Identity Provider's local `Logging.GetLogger` instead of shared Observability
