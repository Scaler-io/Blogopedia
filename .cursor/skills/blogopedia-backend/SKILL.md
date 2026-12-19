---
name: blogopedia-backend
description: Implements consistent Blogopedia .NET backend work in the single solution with clean architecture, repositories, light versioned controllers, FluentValidation, AutoMapper, and per-service Swagger examples. Use when adding or changing APIs, controllers, services, repositories, validators, mappings, workers, Gateway, Identity Server, shared libraries, contracts, persistence, host bootstrap, Serilog, OpenAPI/Swagger, API versioning, middleware, or backend tests.
---

# Blogopedia backend

Read [reference.md](reference.md) for folder trees, code templates, host, DI, pipeline, and appsettings.

## Before coding

1. Read `Docs/blogopedia-build-plan.md` for the owning service, route family, store, and auth rule.
2. Open `src/backend/Blogopedia.Backend.sln` context and the target project files.
3. Read `Blogopedia.Contracts`, `Blogopedia.Observability`, and `Blogopedia.Hosting` before adding a host helper.
4. Confirm the change belongs to one owner: Identity Server, Gateway, a domain service, a worker, or `shared`.
5. Read the feature's existing folders in every layer. Extend them. Do not start a parallel layout.
6. Follow `.cursor/skills/blogopedia-shared/SKILL.md` when the helper is reusable across hosts.

## Clean code, no overcomplication

- Build the smallest design that serves the feature. Do not add MediatR, CQRS pipelines, generic `IRepository<T>`, unit-of-work wrappers, specification patterns, base controllers, or extra layers unless the user asks.
- One public type per file. File name matches the type. Namespace matches the folder.
- Classes are `sealed` by default. Use primary constructors for DI, as the shared projects do.
- Short methods, guard clauses, intention-revealing names, `async` end to end with `CancellationToken`.
- No dead code, commented-out code, magic strings, or catch-and-ignore. Constants come from `Blogopedia.Contracts` or the owning service.
- Package versions live in `Directory.Packages.props`. Add `Asp.Versioning.*`, `FluentValidation*`, and `AutoMapper` there the first time a project needs them.

## Clean architecture

Dependencies point inward: Api → Application → Domain. Infrastructure → Application and Domain. Api references Infrastructure only to compose DI.

| Layer | Owns | Never contains |
|---|---|---|
| Domain | Entities, value objects, enums, domain events, invariants | EF, AutoMapper, FluentValidation, HTTP, logging setup |
| Application | Service interfaces and implementations, repository interfaces, application models, validators, mapping profiles, options | DbContext, SQL, HTTP types, controllers |
| Infrastructure | DbContext, entity configurations, repositories, messaging, caching, provider adapters, hosted services | Business rules, HTTP contracts |
| Api | Versioned controllers, request/response contracts, contract mapping profiles, Swagger examples, DI composition | Business rules, data access |

## Feature folders

Inside every reserved layer folder, group types by feature. The feature name is the plural resource, for example `Posts` or `Categories`. Versioned Api folders add `V{n}` first.

- Api: `Controllers/V1/`, `Contracts/V1/<Feature>/`, `Mapping/V1/`, `OpenApi/Examples/V1/<Feature>/`
- Application: `Abstractions/<Feature>/`, `Services/<Feature>/`, `Validators/<Feature>/`, `Mapping/<Feature>/`, `Errors/<Feature>/`, `Options/`
- Domain: `Entities/<Feature>/`, `Enums/<Feature>/`, `Events/<Feature>/`
- Infrastructure: `Persistence/Repositories/<Feature>/`, `Persistence/Configurations/<Feature>/`, `Messaging/<Feature>/`, `Caching/<Feature>/`

Existing flat files stay where they are until that feature is reworked. Do not move them as a drive-by.

## Data access through repositories

- Every read and write goes through a repository. The interface is `Application/Abstractions/<Feature>/I<Entity>Repository.cs`. The implementation is `Infrastructure/Persistence/Repositories/<Feature>/<Entity>Repository.cs`.
- One repository per aggregate with explicit methods such as `GetByIdAsync`, `ListAsync(PagingQuery, ...)`, `AddAsync`, `UpdateAsync`. Return domain entities or paged results, never `IQueryable` or persistence models.
- Repositories hold queries and persistence only. No business rules, validation, or mapping to API contracts.
- Only Infrastructure touches `DbContext`, Mongo, Redis, or Azure clients.
- Notification Service's `*Store` types are its repositories. Keep those names unless the user asks to rename them.

## Application services

- `Application/Services/<Feature>/<Feature>Service.cs` implements `Application/Abstractions/<Feature>/I<Feature>Service.cs`.
- A service method validates input, loads through repositories, calls domain behavior, saves, publishes events, and maps the result to an application model.
- Public service methods return `Result<T>`, or `Result` when there is no payload. Never return `null` to mean "not found".
- Services never build HTTP results or `ErrorResponse`. Hosting turns every failure into the Blogopedia error envelope.
- Services own application logging: `Serilog.ILogger`, `Here()`, `MethodEntered()`, `MethodExited()` in `try` / `finally`.

## Results and errors

The shared response models live in `Blogopedia.Contracts.Http`. Every API service uses them. Do not create a local `Result`, `ApiResponse`, error class, or exception middleware in a service.

- `Result<T>` / `Result`: `Success(value)`, `Failure(ApiError)`, `IsSuccess`, `Value`, `Error`, and `Map(...)` to change the payload type.
- `ApiError`: `Type`, `Code`, `Message`, `Details`, built with `ApiError.BadRequest`, `Unauthorized`, `Forbidden`, `NotFound`, `Conflict`, `Validation`, or `Internal`. The type picks the HTTP status. The code defaults to `ErrorCodes`. A service may pass its own snake_case code, such as `post_already_published`.
- `ApiException`: carries an `ApiError` for failures that must abort from code that cannot return a `Result`, such as a deep infrastructure call. Hosting maps it like a failed `Result`.

Which one to use:

| Situation | Use | Response |
|---|---|---|
| Expected business failure: missing, conflict, not allowed | `Result.Failure(ApiError.X(...))` | Envelope with the status for `X` |
| Invalid input | Validator `ValidateAndThrowAsync` | `422`, `validation_failed`, field `details` |
| Failure where returning a `Result` is not practical | `throw new ApiException(ApiError.X(...))` | Envelope with the status for `X` |
| Unexpected exception | Let it bubble | `500`, `internal_error`, message hidden outside Development |

Each service keeps its feature error catalog in `Application/Errors/<Feature>/<Feature>Errors.cs`. A catalog is a static class of `ApiError` factories, for example `PostErrors.NotFound(id)`. Validators reuse catalog codes with `.WithErrorCode(...)`. Do not put service error catalogs in a shared project.

The JSON body stays the plan's envelope `{ traceId, code, message, details: [{ field, issue }] }`. Do not add `errorMessage`, `errors`, or `stackTrace` fields.

## Light controllers

- One controller per feature per version in `Api/Controllers/V{n}/`, namespace `<Name>.Api.Controllers.V{n}`.
- Decorate every controller with `[ApiController]`, `[ApiVersion("1.0")]` (matching its folder), and `[Route("api/v{version:apiVersion}/<service>/<resource>")]`. The URL stays the plan's `/api/v1/<service>/...`.
- Each action maps the request to an application model, calls one service method, maps the result with `result.Map(...)`, and returns it through Hosting's `this.OkOrFailure(...)`, `this.CreatedOrFailure(...)`, or `this.NoContentOrFailure(...)`. Nothing else.
- Controllers do not use repositories or `DbContext`, call validators, catch exceptions, log, or branch on business rules.
- Declare `[ProducesResponseType]` for the success type and `typeof(ErrorResponse)` for each error status so Hosting applies the shared error examples.
- Never return domain entities or persistence models from a controller.

## API versioning

- Use Asp.Versioning with the URL segment reader. Registration lives in `Blogopedia.Hosting` behind `AddBlogopediaHost`, not in a service `Program.cs`. If Hosting does not register it yet, add it there first through `blogopedia-shared`.
- Hosting sets `SubstituteApiVersionInUrl` so OpenAPI documents still match `/api/vN` paths. URLs never contain `v1.0`.
- A new version gets new `Controllers/V2/`, `Contracts/V2/`, `Mapping/V2/`, and `OpenApi/Examples/V2/` folders, an `ApiVersions.V2` constant in Contracts, and `v2` in `OpenApi:Versions`. V1 controllers keep working unchanged.
- Do not mix versions on one controller with `[MapToApiVersion]`. Each version folder carries its own controllers.

## Validation with FluentValidation

- One validator per input model in `Application/Validators/<Feature>/<Model>Validator.cs`, registered by assembly scan in the owning DI extension.
- The application service calls `ValidateAndThrowAsync` before doing work. Hosting's exception middleware maps `ValidationException` to `422` with `ErrorCodes.ValidationFailed` and camelCase field `details`.
- Validators check input shape. Business invariants live in domain entities and services.
- Do not use DataAnnotations or the deprecated `FluentValidation.AspNetCore` auto-validation.

## Mapping with AutoMapper

- Api profiles in `Api/Mapping/V{n}/<Feature>ContractProfile.cs` map contracts to and from application models.
- Application profiles in `Application/Mapping/<Feature>/<Feature>Profile.cs` map entities to application models.
- Profiles are declarative. Use `ForMember` only when names differ. No service calls, I/O, or business logic in a profile.
- Register profiles by assembly scan. AutoMapper 15+ needs a license key: read it from configuration or user-secrets, never commit it.
- Unit test each assembly's configuration with `AssertConfigurationIsValid()`.

## Swagger / OpenAPI

- The OpenAPI generator, Swagger UI, security scheme, transformers, header attributes, correlation header, and error-envelope examples come from `Blogopedia.Hosting`. Do not add a Swagger setup, transformer, or filter in a service.
- Document headers with Hosting's `[OpenApiHeader(HeaderNames.X, "description", required)]`, using names from `Blogopedia.Contracts.Constants.HeaderNames`. Hosting adds `X-Correlation-Id` to every operation, so do not declare it again.
- Each service owns its request and response examples in `Api/OpenApi/Examples/V{n}/<Feature>/<Name>Example.cs`, implementing Hosting's `IOpenApiExample<T>`. Attach them with `[OpenApiRequestExample]` and `[OpenApiResponseExample]`. Hosting scans the Api assembly.
- Do not add service examples to Hosting or Contracts. Hosting keeps only the example plumbing and the shared error-envelope examples.

## Tests

Each service keeps one `tests/<Name>.Tests` project, split by folder:

- `Unit/<Feature>/`: business logic tests for services with fake repositories, validators, domain entities, and AutoMapper configuration. No I/O.
- `Integration/<Feature>/`: repositories against a real store, and the API through `WebApplicationFactory<Program>` with versioned routes, envelope, auth, and Swagger documents.
- `E2E/<Feature>/`: flows through Gateway against the running compose stack.
- `Fixtures/`: factories, fakes, and builders shared by those folders.

Mark every test class with `[Trait("Category", "Unit" | "Integration" | "E2E")]`. CI excludes `E2E` unless the stack is up. Prefer small hand-written fakes in `Fixtures/`. Name tests by behavior. Do not move existing root-level test files as a drive-by.

## Other implementation rules

- Follow `.cursor/rules/04-backend-directory-structure.mdc` for reserved folders.
- Keep `Program.cs` thin: shared host setup, service DI, shared pipeline, run.
- Put service-specific controllers, repositories, validators, profiles, and options in the owning host DI extensions.
- Put shared envelopes, paging, and cross-service contracts in `Blogopedia.Contracts`.
- Put Serilog, log sinks, logger extensions, and OpenTelemetry/Jaeger tracing in `Blogopedia.Observability`.
- Put HTTP/worker bootstrap, API versioning, OpenAPI/Swagger, `/health`, correlation, request logging, and exception middleware in `Blogopedia.Hosting`.
- Do not copy `LoggerConfig`, Swagger folders, or middleware into a service.
- Do not add `Blogopedia.Shared` or `Blogopedia.Infrastructure`.
- Do not share entities or databases across services.
- Internal routes stay off YARP and require machine tokens.
- Keep the Blogopedia error envelope. Do not switch to Groceteria `ApiResponse`.
- Workers keep the same repository and service split inside their existing folders (`Consumers/`, `Services/`, `Data/`). Consumers stay as light as controllers.
- Identity Server stays a Duende host with Razor Pages and its existing folders. Its `/api/v1/identity/admin/accounts/**` controllers follow the versioned controller rules.
- Identity Server account forms keep antiforgery tokens, server-side validation, and parameterized Identity or EF calls. Browser AJAX may skip a full page refresh, but it must not replace those server checks.
- Identity Server 2FA resend stays disabled for 60 seconds after a code is issued. Enforce that cooldown on the server, not only in the page script.
- When a service, worker, or Gateway needs a `client_id`, scope, audience, or client secret, register it in the Identity console through the Chrome DevTools MCP with `.cursor/skills/blogopedia-identity-config/SKILL.md`. Do not edit `IdentityCatalog`, the seeder, Identity Server appsettings, or `ids_config_db` for it, and never hardcode the secret. The service reads its client id and secret from configuration supplied by gitignored `deploy/.env` or user-secrets.
- When a domain service API is added, changed, or needs to be public, onboard it into Gateway in the Gateway SPA portal through the Chrome DevTools MCP with `.cursor/skills/blogopedia-gateway-onboarding/SKILL.md`. Do not add routes to Gateway appsettings, `gateway_db`, or scripts.
- When the feature or service is finished, create or update its collections in `docs/postman/<service>/` with `.cursor/skills/blogopedia-postman/SKILL.md`.

## Host workflow

1. Call shared Hosting setup from `Program.cs`.
2. Register only that host's services, repositories, validators, and profiles.
3. Map `/health` through Hosting.
4. Enable Development Swagger for Gateway and domain APIs.
5. Give Identity Server shared logging, correlation, health, and exception handling. Keep OIDC endpoints outside Swagger unless a later account-write API needs it.
6. Give workers shared Serilog through Hosting worker setup.

## Done when

- [ ] Change matches the plan, the layer boundaries, and the feature folders
- [ ] Data access goes through repositories. Services hold the logic. Controllers only map and delegate
- [ ] Services return `Result<T>` / `Result` with shared `ApiError` failures. Controllers return through `OkOrFailure`, `CreatedOrFailure`, or `NoContentOrFailure`
- [ ] Controllers live in `Controllers/V{n}/` with `[ApiVersion]` and the `api/v{version:apiVersion}/...` route
- [ ] Inputs have FluentValidation validators. Mapping uses AutoMapper profiles
- [ ] Swagger headers use Hosting attributes. Examples live in the service's `OpenApi/Examples/V{n}/`
- [ ] Tests sit in `Unit/`, `Integration/`, or `E2E/` with a `Category` trait
- [ ] Reusable host helpers live in the shared projects
- [ ] Contracts remain compatible, or the user approved a break
- [ ] `dotnet build src/backend/Blogopedia.Backend.sln` succeeds
- [ ] Touched tests run
