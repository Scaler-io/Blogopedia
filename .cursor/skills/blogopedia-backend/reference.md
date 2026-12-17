# Blogopedia backend reference

Groceteria-style hosts on Blogopedia layers. Copy the thin-host shape. Keep Blogopedia contracts, stores, and shared projects.

## Shared map

| Groceteria source | Blogopedia home | Owns |
|---|---|---|
| `Groceteria.Shared` | `Blogopedia.Contracts` | Error envelope, paging, tenants, roles, permissions, clients, scopes, claims, header names, later event names |
| `Groceteria.Infrastructure` logger | `Blogopedia.Observability` | Serilog, enrichers, console sink, optional Elasticsearch sink, OpenTelemetry tracing to Jaeger, `Here()`, `MethodEntered()`, `MethodExited()` |
| Per-host Swagger and middleware copies | `Blogopedia.Hosting` | `AddBlogopediaHost`, `UseBlogopediaHost`, worker host setup, OpenAPI/Swagger UI, `/health` |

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

## Worker `Program.cs`

```csharp
var builder = Host.CreateApplicationBuilder(args);

builder.AddBlogopediaWorkerHost();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
```

## Domain service folders

Use the reserved folders already present in each domain service:

- `Application/Abstractions` — interfaces and application DTOs
- `Application/Services` — application services
- `Application/Options` — service options
- `Domain/Entities` — entities and value objects
- `Domain/Enums` — statuses and closed catalogs
- `Domain/Events` — domain events
- `Infrastructure/Persistence` — stores and persistence models
- `Infrastructure/Messaging` — consumers and publishers
- `Infrastructure/Caching` — cache adapters
- `Api/Controllers`, `Api/Contracts`, `Api/Middleware`

Do not leave interfaces, services, or entities on a project root.

## Service DI

Keep service wiring in the owning host, for example `Configuration/` or a small DI extension file already reserved by that project.

Register:

- Controllers or endpoint maps owned by that service
- Application and Infrastructure services
- Store, cache, and broker options for that service only

Do not register a second Serilog logger, Swagger generator, correlation middleware, or exception middleware.

## Shared pipeline

HTTP hosts, through Hosting:

1. Correlation
2. Request logging
3. Exception middleware that writes the Blogopedia error envelope
4. HTTPS, auth, controllers or YARP as the host requires
5. `/health`
6. Development OpenAPI documents and Swagger UI at `/swagger` for Gateway and domain APIs. Each configured API version gets its own `/openapi/{version}.json` document.

Keep `/api/v1` path versioning. A host can add later versions such as `/api/v2` by listing them in `OpenApi:Versions` and routing those controllers under the matching `/api/vN` prefix. Do not add Asp.Versioning groups.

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

Paging query: `page`, `pageSize`, `sort`. Max `pageSize` is 50.

Paged response: `items`, `page`, `pageSize`, `totalCount`.

## Do not copy from Groceteria

- Duplicated Swagger, middleware, or `LoggerConfig` files in each host
- Newtonsoft as the default serializer
- Asp.Versioning and `api/v{version}` routes
- Single-project APIs in place of Api / Application / Domain / Infrastructure
- SQL Server identity stores
- Ocelot gateway
- Groceteria `ApiResponse` envelopes
- Identity Provider's local `Logging.GetLogger` instead of shared Observability
