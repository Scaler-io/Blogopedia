# Blogopedia Service Catalog and Contracts

This plan defines **what services exist**, **who uses them**, **how they collaborate**, and **the contracts and models** for **Blogopedia**. Implementation details (code and library wiring) stay out of scope. Authentication is owned by **Duende IdentityServer**. There are two login tenants, two login pages, two ASP.NET Identity user stores, role assignment plus permission maps, and client-credentials tokens for every machine-to-machine call.

The present solution already splits **Identity Server** (`src/backend/identity-server`) from **Identity Service** (`src/backend/services/identity-service`). This plan keeps that split. Identity Server is the OIDC host and the writer of tenant user stores. Identity Service is the Gateway-facing profile and directory API, and it reads those user stores for account and user details.

## Delivery tracking

This document is the architecture and contract source. Slice status, completed work, next todos, and deferred items live in the delivery trackers below. Update the matching tracker when a slice changes.

- Identity Server: [`identity-server-implementation-plan.md`](identity-server-implementation-plan.md) — admin tenant, auth UX, email delivery, Admin Account Center, user tenant, account write APIs, Gateway and SPA OIDC
- Gateway control plane: [`gateway-implementation-plan.md`](gateway-implementation-plan.md) — YARP config in `gateway_db`, management API, OpenAPI import, subscription keys, Gateway SPA
- Admin SPA (`src/webapps/admin-spa`): dashboard shell, tracked below

### Admin SPA

Dashboard shell with dummy data. No backend or Gateway calls yet.

Completed:

- [x] OIDC login and logout through Identity Server (`blogopedia-admin-spa`, authorization code with PKCE, refresh tokens). Unauthenticated visits redirect to `/admin/account/login`; the SPA has no login form.
- [x] Account center link to Identity Server `/admin/account/manage`, opened from the topbar account menu
- [x] Dashboard shell in `src/app/layout` (sidebar, topbar) on the shared green design-system tokens
- [x] Shell and dashboard restyled to the Stitch "Dashboard — Desktop/Mobile" screens (`screens/dashboard-*`): profile card sidebar, hairline KPI cards, pending review list, weekly publishing chart, moderation queue, `bp:*` stroke icons, phone drop-down drawer. Reference: `.cursor/skills/blogopedia-design-system/admin-dashboard.md`
- [x] NgRx root state (`auth`, `sidenav`, `mobileView`) and the `dashboard` feature state, with the dashboard fed by a mock service behind `DASHBOARD_SERVICE_TOKEN`
- [x] Permission-gated menu and placeholder routes for the planned screens: review queue, posts, categories and tags, comment moderation, users, staff directory, settings, audit log, notifications
- [x] Unit tests for the claim mapper, permission filtering, and sidebar; `ng build` passes

Deferred:

- Gateway-backed data replacing the mock dashboard service
- The real screens behind each placeholder route
- Checking the role-based menu against live tokens for each admin role (login with 2FA was not exercised in this slice)
- XSS hardening (strict CSP, Trusted Types, sanitized Markdown rendering, short admin access-token and absolute refresh-token lifetimes) and an explicit decision on an Admin-only security BFF before the review queue or manager editor renders user-authored post bodies

## Product boundaries

- **Admin SPA** (Angular 22, module-based): roles `ADMIN`, `Content-Manager`
- **User SPA** (Angular 22, module-based): roles `USER` (Reader), `Content-Creator`
- **Gateway SPA** (Angular 22, module-based): role `Gateway-Admin`; onboards APIs into the Gateway and issues subscription keys
- **Mobile app** (React Native): same User SPA capabilities (read, comment, like, create/submit posts)
- **Publishing rule**: Content Creators submit drafts. Content Managers review and publish.
- **Features**: published post list/read, categories, tags, author profiles, full-text search, comments with moderation, likes/bookmarks/view counts, cover images and attachments, notifications
- **Identity**: Duende IdentityServer. One IdentityServer process hosts two tenants: `user` and `admin`. App roles and permission maps live in those tenant stores. Runtime API authorization uses **permissions**. Roles remain the assignment groups that grant those permissions.

### Tenants and roles

**User tenant** (`tenant = user`) — User SPA and Mobile

- Role `USER` → Reader
- Role `Content-Creator` → Content Creator; also has Reader capabilities
- Accounts are public Blogopedia users
- Self-registration creates a `USER`. `Content-Creator` is granted by ADMIN

**Admin tenant** (`tenant = admin`) — Admin SPA and Gateway SPA

- Role `Content-Manager` → Content Manager
- Role `ADMIN` → Admin; ADMIN can perform Content Manager actions and site administration
- Role `Identity-Admin` → Identity platform administrator; manages Identity Server clients, API resources, API scopes, identity resources, and client secrets through the Identity Server console. `ADMIN` does not include `Identity-Admin`, and `Identity-Admin` does not include `ADMIN` (separation of duties). One staff account may hold both roles
- Role `Gateway-Admin` → Gateway platform administrator; onboards APIs, edits YARP routes and clusters, publishes or disables APIs, and manages subscriptions and keys through the Gateway SPA. Like `Identity-Admin`, it is separate from `ADMIN`, and one staff account may hold several of these roles
- Staff accounts are created by ADMIN. Admin SPA has no public self-registration

A person may hold more than one role **inside one tenant**. The effective role set is the union of that account’s roles. The effective permission set is the union of the permissions mapped to those roles. A user-tenant account cannot sign in to Admin SPA. An admin-tenant account cannot sign in to User SPA or Mobile. The same email may exist in both tenants as two separate accounts with separate ids.

### Roles and permissions

Roles answer **who the account is**. Permissions answer **what the token may do**.

Identity Server stores, per tenant:

- the permission catalog
- the role catalog
- role-permission maps
- user-role assignments

Identity Server computes effective permissions at token issue and refresh from the current role-permission maps. Domain APIs, Gateway permission gates, and both SPAs authorize on **permission claims**. Role claims stay on the token for UI labels, directory filters, and coarse product language. Ownership, tenant, publication state, and resource rules still live in the owning domain service.

v1 does not assign permissions directly to a user. ADMIN assigns roles. Permission changes for a role take effect on the next access-token refresh. Per-user extra permissions and custom roles are deferred.

### Role capabilities

- **Reader**: browse/search published posts, read comments, comment, like, bookmark, view own profile and notifications
- **Content Creator**: Reader capabilities plus create/edit own drafts, upload media for own posts, submit for review, see own unpublished posts, receive review outcomes
- **Content Manager**: review queue, approve/publish/reject/unpublish any post, moderate comments, manage categories/tags, view engagement summaries, **view the normal (user-tenant) user list**
- **ADMIN**: Content Manager capabilities plus site settings, maintenance flags, featured posts, staff directory, role assignment, account activate/deactivate, audit access
- **Identity-Admin**: Identity Server console only — read the OIDC configuration, manage API scopes, API resources, and identity resources, register clients with grant types, scopes, and redirect URIs, and generate or revoke client secrets. No content, settings, or staff capabilities
- **Gateway-Admin**: Gateway SPA only — read stored and live Gateway config, import APIs from OpenAPI documents, edit routes and clusters, publish or disable APIs, create subscriptions, assign APIs, and issue, regenerate, suspend, or revoke subscription keys. No content, settings, staff, or Identity console capabilities

### Permission catalog

Permission names use `resource:action`. Each tenant has its own catalog. A permission from the user catalog never authorizes an admin-tenant route, and the reverse is also true.

**User tenant permissions**

- `post:read-published` — read published posts, categories, tags, search
- `post:read-own` — read own posts in any status
- `post:create` — create a draft
- `post:update-own` — edit own `Draft`, `Rejected`, or `Unpublished` post and attach cover/attachments
- `post:delete-own-draft` — delete own `Draft`
- `post:submit` — submit or resubmit own post
- `media:upload-own` — upload cover, attachment, or avatar
- `comment:read` — read comment threads
- `comment:write` — create a comment on a published post
- `comment:update-own` — edit own comment
- `comment:delete-own` — soft-delete own comment
- `like:write` — like or unlike
- `bookmark:write` — bookmark or unbookmark and list own bookmarks
- `profile:read-own` — read `/me`
- `profile:update-own` — update own display name, bio, avatar
- `notification:read-own` — read and mark own inbox

**Admin tenant permissions**

- `post:read-any` — list and open any post, including the review queue
- `post:update-any` — manager edit of content fields
- `post:review` — open review, approve, reject
- `post:publish` — publish or republish
- `post:unpublish` — unpublish
- `post:feature` — set featured flag
- `category:manage` — create, update, activate categories
- `tag:manage` — create and update tags
- `comment:moderate` — list, hide, restore comments
- `media:manage` — admin media list and manager delete
- `engagement:read-admin` — raw engagement counts
- `user:list` — list and view user-tenant accounts
- `user:read` — read one user-tenant account
- `staff:list` — list and view admin-tenant staff
- `staff:manage` — create staff accounts
- `account:assign-roles` — grant or revoke roles in either tenant
- `account:activate` — activate or deactivate accounts in either tenant
- `account:reset-password` — ADMIN password reset
- `settings:read` — read admin settings
- `settings:update` — write settings, featured posts, maintenance
- `audit:read` — query audit records
- `profile:read-own` — read staff `/me`
- `profile:update-own` — update staff profile
- `notification:read-own` — staff inbox
- `identity-config:read` — view Identity Server clients, API resources, API scopes, and identity resources
- `identity-resource:manage` — create, update, and delete API scopes, API resources, and identity resources
- `identity-client:manage` — create, update, and delete clients, grant types, allowed scopes, redirect URIs, CORS origins, and token lifetimes
- `identity-secret:manage` — generate and revoke client secrets
- `gateway-config:read` — read Gateway APIs, routes, clusters, subscriptions, policies, and stored and live config
- `gateway-api:manage` — import, create, edit, publish, disable, and delete Gateway APIs, routes, and clusters
- `gateway-subscription:manage` — create, edit, suspend, activate, revoke, and delete subscriptions, assign APIs, and regenerate keys

The four `identity-*` permissions authorize the Identity Server console (Razor Pages on the admin-tenant cookie). Gateway and domain APIs never consume them. The three `gateway-*` permissions authorize only the Gateway management API under `/api/v1/gateway/**`.

### Role to permission maps

**`USER`**

- `post:read-published`, `comment:read`, `comment:write`, `comment:update-own`, `comment:delete-own`
- `like:write`, `bookmark:write`
- `profile:read-own`, `profile:update-own`, `notification:read-own`
- `media:upload-own` for `Avatar` only

**`Content-Creator`**

- every `USER` permission
- `post:read-own`, `post:create`, `post:update-own`, `post:delete-own-draft`, `post:submit`
- `media:upload-own` for cover and attachments

**`Content-Manager`**

- `post:read-any`, `post:update-any`, `post:review`, `post:publish`, `post:unpublish`, `post:feature`
- `category:manage`, `tag:manage`
- `comment:moderate`, `media:manage`, `engagement:read-admin`
- `user:list`, `user:read`
- `profile:read-own`, `profile:update-own`, `notification:read-own`

**`ADMIN`**

- every `Content-Manager` permission
- `staff:list`, `staff:manage`
- `account:assign-roles`, `account:activate`, `account:reset-password`
- `settings:read`, `settings:update`
- `audit:read`

**`Identity-Admin`**

- `identity-config:read`, `identity-resource:manage`, `identity-client:manage`, `identity-secret:manage`
- `profile:read-own`, `profile:update-own`, `notification:read-own`

**`Gateway-Admin`**

- `gateway-config:read`, `gateway-api:manage`, `gateway-subscription:manage`
- `profile:read-own`, `profile:update-own`, `notification:read-own`

Anonymous browse still works without a token for published content, search, public settings, and ready media on published posts. Authenticated writes require the matching tenant token **and** the permission for that action.

## Target topology

```mermaid
flowchart TB
  subgraph clients [Clients]
    AdminSpa[AdminSpa]
    UserSpa[UserSpa]
    MobileApp[MobileApp]
    GatewaySpa[GatewaySpa]
  end

  IdentityServer[DuendeIdentityServer]
  Gateway[YarpGateway]

  subgraph apis [Domain APIs .NET 10]
    IdentityApi[IdentityService]
    ContentApi[ContentService]
    MediaApi[MediaService]
    CommentApi[CommentService]
    EngagementApi[EngagementService]
    SearchApi[SearchService]
    NotificationApi[NotificationService]
    SettingsApi[SettingsService]
    AuditApi[AuditService]
  end

  subgraph workers [Background Console Apps]
    SearchWorker[SearchIndexerWorker]
    NotifyWorker[NotificationDispatcherWorker]
    MediaWorker[MediaProcessorWorker]
    EngagementWorker[EngagementAggregatorWorker]
    AuditWorker[AuditProjectorWorker]
  end

  Broker[RabbitMqMassTransit]
  Redis[(Redis)]
  Postgres[(Postgres)]
  Mongo[(MongoDB)]
  ElasticLogs[(ElasticsearchLogs)]
  ElasticSearch[(ElasticsearchContentIndex)]
  Jaeger[JaegerOTEL]
  UserStore[(user_users_db)]
  AdminStore[(admin_users_db)]
  GatewayDb[(gateway_db)]

  AdminSpa -->|"OIDC admin login"| IdentityServer
  UserSpa -->|"OIDC user login"| IdentityServer
  MobileApp -->|"OIDC user login"| IdentityServer
  GatewaySpa -->|"OIDC admin login"| IdentityServer
  AdminSpa --> Gateway
  UserSpa --> Gateway
  MobileApp --> Gateway
  GatewaySpa -->|"/api/v1/gateway"| Gateway
  Gateway -->|"routes, clusters, subscriptions"| GatewayDb

  Gateway --> IdentityApi
  Gateway --> ContentApi
  Gateway --> MediaApi
  Gateway --> CommentApi
  Gateway --> EngagementApi
  Gateway --> SearchApi
  Gateway --> NotificationApi
  Gateway --> SettingsApi
  Gateway --> AuditApi
  Gateway -->|"proxy account writes"| IdentityServer

  IdentityServer --> UserStore
  IdentityServer --> AdminStore
  IdentityApi -->|"read account and user details"| UserStore
  IdentityApi -->|"read account and user details"| AdminStore
  IdentityApi -->|"client credentials for account writes"| IdentityServer
  SearchWorker -->|"client credentials"| IdentityApi
  NotifyWorker -->|"client credentials"| IdentityApi
  ContentApi -->|"client credentials"| IdentityApi
  MediaApi -->|"client credentials"| ContentApi
  EngagementApi -->|"client credentials"| ContentApi
  CommentApi -->|"client credentials"| ContentApi

  ContentApi --> Broker
  MediaApi --> Broker
  CommentApi --> Broker
  EngagementApi --> Broker
  IdentityApi --> Broker
  SettingsApi --> Broker
  IdentityServer --> Broker

  Broker --> SearchWorker
  Broker --> NotifyWorker
  Broker --> MediaWorker
  Broker --> EngagementWorker
  Broker --> AuditWorker

  SearchWorker --> ElasticSearch
  SearchApi --> ElasticSearch
```

YARP is the only public HTTP entry for **Blogopedia business APIs**. IdentityServer is a separate public OIDC host with its own issuer URL. Browser and mobile clients never call domain services directly. Service-to-service and worker-to-service HTTP calls use IdentityServer client-credentials tokens on the internal network. Observability (OTEL traces to Jaeger, logs to Elasticsearch) is platform infrastructure, not a product service.

## Observability

Logs and traces are shared platform concerns. Each HTTP host and worker owns only its process settings. Shared setup lives in `Blogopedia.Observability` and is started by `AddBlogopediaHost` or `AddBlogopediaWorkerHost`.

- Application logs: Serilog console locally, optional Elasticsearch sink per process. Each host keeps its own `Observability:Elasticsearch:IndexPattern`.
- Traces: OpenTelemetry tracing exported to Jaeger over OTLP. Jaeger is the trace store. The old Jaeger agent protocol is not the Blogopedia export path.
- Trigger: each host keeps `Observability:OpenTelemetry`. Tracing starts only when that host sets `Enabled` to `true`.
- Identity: each host sets its own `Observability:OpenTelemetry:ServiceName`, matching the process identity used in log index names, for example `Blogopedia.ContentService.Api` or `Blogopedia.Gateway`.
- Instrumentation: HTTP hosts trace inbound ASP.NET Core requests and outbound `HttpClient` calls. Workers trace outbound `HttpClient` calls. `/health`, `/swagger`, and `/openapi` stay out of traces.
- Export: local default endpoint is `http://localhost:4317` with gRPC. Compose later points hosts at the Jaeger collector on the internal network.
- Correlation: request logs keep `X-Correlation-Id`. When a trace is active, logs also carry `TraceId` and `SpanId` so Elasticsearch and Jaeger can be joined.
- Local `dotnet run` leaves OpenTelemetry disabled until Jaeger is available. Enabling it must not stop a host if the collector is down.

MassTransit tracing joins this shared setup when the broker is wired.

## Service catalog

### Edge, identity, and clients

**1. Identity Server (`identity-server`)** — Duende IdentityServer on .NET 10

- Single IdentityServer for the whole solution
- Two tenants in one process: `user` and `admin`
- Two ASP.NET Identity stacks, one per tenant, following the dual-store pattern used by the Blogsphere IdentityService host
- Two hosted login experiences:
  - User login page: `/user/account/login` (also register, forgot password, logout)
  - Admin login page: `/admin/account/login` (login, 2FA, forgot/reset password, and logout; no public register)
  - Admin Account Center: `/admin/account/manage/**` for a signed-in admin to change password, add and verify a phone number, and manage 2FA over email or SMS
  - Identity console: `/admin/identity/**` for `Identity-Admin` staff to manage `ids_config_db` (clients, grant types, scopes, API resources, identity resources, secrets). Writes need a fresh step-up code, behind the `IdentityAdmin:Enabled` switch
- Issues user access tokens after Authorization Code + PKCE
- Issues machine access tokens after Client Credentials
- Owns credentials, lockout, roles, permissions, role-permission maps, and tenant membership
- Writes and migrates the tenant user stores
- Exposes account-management write APIs for ADMIN
- May expose a narrow internal account API for Identity Server self-checks; Identity Service does **not** depend on that API for directory reads
- Postgres only:
  - `ids_config_db` — clients, API resources, scopes, identity resources
  - `ids_operational_db` — persisted grants, authorization codes, refresh tokens, signing key metadata
  - `user_users_db` — user-tenant accounts, passwords, roles, permissions, role maps, claims
  - `admin_users_db` — admin-tenant accounts, passwords, roles, permissions, role maps, claims
  - Data-protection keys persist with Identity Server so login cookies survive restarts
- Does **not** own Blogopedia profile fields (bio, avatar, preferred categories)
- Does **not** serve `/api/v1/identity/me`, author cards, or directory GETs

Host shape, adapted from Blogsphere IdentityService onto the present `IdentityServer.Host` project:

- Duende IdentityServer with ASP.NET Identity
- configuration and operational stores on Postgres, seeded from the Blogopedia client/scope catalog
- custom `IProfileService` that loads the matching tenant user, roles, and effective permissions
- Razor Pages under `Areas/User` and `Areas/Admin`
- return-URL guard against registered SPA and Mobile redirect URIs
- custom token providers for email confirmation and emailed password-reset links
- generated six-digit security codes (hashed, five-minute expiry, 60-second resend cooldown) for admin 2FA and Account Center verification, delivered by email or SMS through Notification Service; no authenticator apps or token-provider codes
- signing credential from a configured certificate, or a development credential
- MassTransit publishing of account events
- development seeding of permissions, roles, role maps, and bootstrap accounts

What this plan does **not** copy from Blogsphere:

- Resource Owner Password grant, Postman password clients, or a BFF delegation grant
- routing a store by email domain (Blogopedia selects the store from `client_id` / tenant)
- storing bio, avatar, or social profile fields on the Identity user
- SQL Server, one shared Identity database, or in-memory clients as the durable config store
- a `*` permission wildcard for admin; ADMIN receives the explicit admin catalog
- Google or other external login in v1

**2. YARP Gateway (`gateway`)**

- Single HTTP(S) front door for Admin SPA, User SPA, Mobile, and Gateway SPA **API** traffic
- Path-based routing to domain APIs. Routes and clusters are stored in `gateway_db` and loaded into YARP by a background refresh job, not hardcoded in config
- Management API under `/api/v1/gateway/**` to onboard APIs from an OpenAPI URL, edit every YARP route and cluster setting, publish or disable APIs, and manage subscriptions
- Subscription keys: an onboarded API can require `X-Blogopedia-Subscription-Key`. Gateway checks the key hash against active subscriptions for that API before proxying
- Proxies Identity Server account-management writes under `/api/v1/identity/admin/accounts/**` so Admin SPA still has one API origin after login
- Validates IdentityServer user access tokens (issuer, audience `blogopedia-api`, signature, expiry)
- Rejects client-credentials tokens on public Gateway routes
- Requires `tenant = admin` for `/api/v1/*/admin/**`
- Requires `tenant = user` for creator `/me` write routes and user engagement/notification writes
- Requires the matching `permission` claim for authenticated write and admin routes
- Named CORS, rate limiter, timeout, and output-cache policies in config. Rate limiting and output cache are in-memory for a single Gateway instance; no Redis
- Forwards validated identity context, including roles and permissions, to downstream APIs
- Health aggregation for compose
- Owns only its own routing and subscription config in `gateway_db`. Does **not** own business data and does **not** host login pages

**3. Admin SPA (`admin-spa`)**

- Angular 22 NgModule app
- Unauthenticated visit redirects to IdentityServer Admin login page
- Screens: dashboard, review queue, post editor (manager), category/tag admin, comment moderation, **normal user list**, staff directory (ADMIN), settings, audit log, notifications
- Talks to IdentityServer for OIDC and to Gateway for APIs
- Hides or disables actions from `permission` claims; role names remain labels

**3a. Gateway SPA (`gateway-spa`)**

- Angular 22 NgModule app on the shared green design system
- Admin tenant, `Gateway-Admin` role; unauthenticated visits redirect to the Admin login page
- Screens: dashboard (stored vs live config), onboarded APIs, OpenAPI import wizard, route editor, cluster editor, live config, subscriptions with show-once keys
- Talks to IdentityServer for OIDC and to Gateway `/api/v1/gateway/**` only
- Hides or disables actions from `gateway-*` permission claims

**4. User SPA (`user-spa`)**

- Angular 22 NgModule app
- Unauthenticated protected actions redirect to IdentityServer User login page
- Screens: home/feed, post detail, search, author profile, comments, likes/bookmarks, notifications, creator workspace (drafts, editor, submit), register via User login host
- Talks to IdentityServer for OIDC and to Gateway for APIs
- Hides creator workspace unless the token has `post:create`

**5. Mobile app (`mobile-app`)**

- React Native client for Readers and Content Creators
- Uses the **user tenant** and the User login page (system browser / custom tab)
- Same User Gateway contracts as User SPA
- Cover image picker uses Media Service upload contract

### Domain APIs (.NET 10)

**6. Identity Service (`identity-service`)**

This is the existing `src/backend/services/identity-service` host. It is a separate process from Identity Server.

- Blogopedia profile records keyed by IdentityServer `sub` + `tenant`
- Stores display name override, bio, avatar media id, preferred categories
- Serves “me”, public author cards, user-tenant directory, and ADMIN staff directory
- On first authenticated `/me`, upserts a profile from token claims
- Reads tenant **user stores** for account and user details: `userName`, `email`, canonical `displayName`, `roles`, effective `permissions`, `isActive`, `emailConfirmed`, `lockoutEnd`, `createdAt`, `lastLoginAt`
- Joins those store rows with local profile rows for directory screens
- Does **not** authenticate users, issue tokens, hash passwords, or write role assignments
- Calls Identity Server with client credentials when an ADMIN account write must be performed through Identity Service, or Gateway proxies those writes to Identity Server directly
- Never returns password hashes, security stamps, authenticator keys, or persisted grants
- Stores it owns:
  - **Postgres** `user_profiles_db` — Reader and Content Creator profiles
  - **Postgres** `admin_profiles_db` — Content Manager and ADMIN profiles
- Stores it reads, with read-only connections:
  - **Postgres** `user_users_db`
  - **Postgres** `admin_users_db`
- Cache: **Redis** for `me` and author cards
- Public author cards read only `user_profiles_db`, plus the matching user-store row for active/display fallback when needed
- Internal directory used by Search Indexer and Notification Dispatcher stays on Identity Service, hydrated from the user stores

**7. Content Service (`content-service`)**

- Owns posts, editorial state machine, categories, tags, featured flags
- Enforces permission, ownership, and review workflow
- Publishes domain events for search, notifications, audit, engagement cleanup
- Store: **Postgres** `content_db`
- Cache: **Redis** for published post lists and post-by-slug

**8. Media Service (`media-service`)**

- Accepts cover images and attachments
- Validates type/size, stores originals, emits `MediaUploaded`
- Serves media metadata and download URLs
- Store: **MongoDB** `media_db` (file binaries via GridFS) + metadata collection
- Access: owner for drafts; public for published post media
- When it must confirm a post is published, it calls Content Service with a client-credentials token

**9. Comment Service (`comment-service`)**

- Threaded comments on **published** posts
- Reader/Creator create, edit own, soft-delete own when the token has the matching comment permission
- Content Manager/ADMIN hide, restore, delete any when the token has `comment:moderate`
- Store: **MongoDB** `comment_db`
- Confirms published status through Content Service using client credentials
- Events: comment created/hidden for notifications and search snippet freshness if needed

**10. Engagement Service (`engagement-service`)**

- Likes, bookmarks, view counts
- Idempotent like/unlike and bookmark/unbookmark
- View registration is fire-and-forget; durable counts live here
- Store: **Postgres** `engagement_db` for likes/bookmarks; **Redis** for hot counters; aggregator worker flushes counts
- Like/bookmark writes require a user-tenant token with `like:write` or `bookmark:write`
- Confirms published status through Content Service using client credentials

**11. Search Service (`search-service`)**

- Query API for published posts: free text, category, tag, author, sort
- Read model only; writes happen in Search Indexer Worker
- Store: **Elasticsearch** content index `blogopedia-posts` (separate from log indices)

**12. Notification Service (`notification-service`)**

- Central email owner: consumes identity email events, renders HTML templates, sends mail, and retries unsent history
- In-app notification inbox and mark read / mark all read remain the later inbox slice
- Recipients and inbox templates for editorial and comment events are produced later by Notification Dispatcher Worker
- Email store: **Azurite / Azure Table Storage** `NotificationHistory` and **Azurite / Azure Blob Storage** `notification-templates`
- Inbox store, when that slice lands: **MongoDB** `notification_db`
- User inbox requires a matching tenant token and `notification:read-own`
- Browser clients still call Gateway only. Email send itself is event-driven and does not need an inbox HTTP call

**13. Settings Service (`settings-service`)**

- Site name, tagline, comments enabled, likes enabled, maintenance mode, default page size, featured post ids
- Public read of non-sensitive settings; ADMIN write requires `settings:update`
- Store: **Postgres** `settings_db`
- Cache: **Redis**

**14. Audit Service (`audit-service`)**

- ADMIN query of editorial and admin actions, gated by `audit:read`
- Written by Audit Projector Worker from domain events
- Store: **Postgres** `audit_db`

### Background processors (.NET console)

**15. Search Indexer Worker (`search-indexer-worker`)**

- Consumes content and media events
- Upserts/deletes Search documents when a post is published, updated while published, unpublished, or cover changes
- Hydrates author name through Identity Service internal API with client credentials

**16. Notification Dispatcher Worker (`notification-dispatcher-worker`)**

- Consumes editorial, comment, and settings events
- Creates notification documents for the correct recipients through Notification Service internals
- Resolves Content Manager and ADMIN recipients through Identity Service internal API with client credentials
- Does not own Azurite history, blob templates, or SMTP delivery. Those stay on Notification Service.

**17. Media Processor Worker (`media-processor-worker`)**

- Consumes `MediaUploaded`
- Produces thumbnail/cover derivatives, marks media `Ready` or `Failed`
- Emits `MediaProcessed` or `MediaProcessingFailed`
- Talks to Media Service internal API with client credentials when it must read or update asset state over HTTP

**18. Engagement Aggregator Worker (`engagement-aggregator-worker`)**

- Flushes Redis view/like counters into Postgres on an interval
- Recalculates post engagement summaries used by Content list cards

**19. Audit Projector Worker (`audit-projector-worker`)**

- Consumes all write-side domain events and appends audit records

### Platform containers (compose, not product APIs)

- Duende IdentityServer
- RabbitMQ
- Postgres (separate databases listed under Data ownership)
- MongoDB
- Redis
- Azurite locally, Azure Table Storage and Azure Blob Storage in Azure
- Elasticsearch (logs + content search indices)
- Jaeger
- Docker Compose network and named volumes

## Authentication and token model

IdentityServer is the token authority. Gateway trusts IdentityServer user tokens. Internal APIs trust IdentityServer machine tokens. Permissions on the user token are the runtime authorization unit. Machine tokens still authorize on scope + `client_id`.

### Clients registered in `ids_config_db`

Interactive public clients (Authorization Code + PKCE, no client secret in the browser/app):

- `blogopedia-admin-spa` — tenant `admin`, redirect to Admin SPA, Admin login page
- `blogopedia-user-spa` — tenant `user`, redirect to User SPA, User login page
- `blogopedia-mobile` — tenant `user`, redirect to Mobile, User login page
- `blogopedia-gateway-spa` — tenant `admin`, redirect to Gateway SPA, Admin login page. Registered in the Identity console, not seed data

Confidential clients (Client Credentials). Each has its own `client_id` and secret, stored outside source control:

- `svc-gateway` is **not** a token consumer for user calls; Gateway validates tokens and does not swap them
- `svc-identity-profile`
- `svc-content`
- `svc-media`
- `svc-comments`
- `svc-engagement`
- `svc-search`
- `svc-notifications`
- `svc-settings`
- `svc-audit`
- `worker-search-indexer`
- `worker-notification-dispatcher`
- `worker-media-processor`
- `worker-engagement-aggregator`
- `worker-audit-projector`

### API resources and scopes

User API audience: `blogopedia-api`

User scopes:

- `blogopedia.api` — call Gateway business APIs
- `openid`, `profile`, `email`, `roles`, `permissions` — OIDC identity plus role and permission claims
- `offline_access` — refresh tokens for SPA and Mobile

Machine scopes (not issued to SPA/Mobile clients):

- `identity.internal` — Identity Server account-write internals and Identity Service internal directory
- `content.internal`
- `media.internal`
- `comments.internal`
- `engagement.internal`
- `search.internal`
- `notifications.internal`
- `settings.internal`
- `audit.internal`

A confidential client receives only the internal scopes it needs. Example: Notification Dispatcher gets `identity.internal` and `notifications.internal`. Search Indexer gets `identity.internal` and `search.internal`.

`blogopedia-api` lists `role` and `permission` in its user claim types so both appear on the access token.

### User token claims

- `iss` — IdentityServer issuer
- `aud` — `blogopedia-api`
- `sub` — account id, unique within that tenant database
- `tenant` — `user` or `admin`
- `email`
- `name`
- `role` — one or more tenant roles
- `permission` — one or more effective permission names for those roles
- `client_id` — `blogopedia-admin-spa`, `blogopedia-user-spa`, `blogopedia-mobile`, or `blogopedia-gateway-spa`

Gateway rejects a token whose `tenant` does not match the route family. Gateway also rejects an authenticated route when the required `permission` claim is missing.

Role and permission claims are repeated claims, one value per role or permission. They are not a JSON blob or a comma-separated string.

`/connect/userinfo` returns the same role and permission claims for a user access token that requested `roles` and `permissions`.

### Machine token claims

- `aud` — the target internal API audience, or a shared `blogopedia-internal` audience with per-scope authorization
- `client_id` — calling service or worker
- `scope` — granted internal scopes
- no `sub` user, no `role`, no `permission`

Internal endpoints authorize on scope + calling `client_id`. They do not accept user access tokens.

### Login page routing

Tenant and user store are selected from the `tenant` property of the `client_id` on `/connect/authorize`:

- `blogopedia-admin-spa` or `blogopedia-gateway-spa` (tenant `admin`) → admin store, `/admin/account/login`
- `blogopedia-user-spa` or `blogopedia-mobile` (tenant `user`) → user store, `/user/account/login`

If an already signed-in user-tenant cookie hits an Admin authorize request, IdentityServer does not reuse that session. It sends the browser to the Admin login page. The reverse is also true. Each tenant has its own authentication cookie name so the two login sessions can coexist in one browser.

Store selection never uses email domain. The same email may exist in both stores as two accounts.

### Identity Server user-store model

Each tenant store is an ASP.NET Identity database:

- `User` with account fields, `IsActive`, `LastLoginAt`, lockout, confirmation flags
- `Role` with description and system-role flag
- `Permission` with name, description, category, system-permission flag
- `UserRole` and `RolePermission` join rows
- Identity claims, logins, and tokens tables

Identity Server `IProfileService`:

1. Resolves the tenant from the authenticated client and cookie
2. Loads the user from that tenant store only
3. Loads assigned roles
4. Loads distinct permissions from the role-permission map
5. Issues `role` and `permission` claims
6. `IsActiveAsync` is false when the user is missing, inactive, or locked out

### User login workflow

```mermaid
sequenceDiagram
  participant User
  participant Spa as UserSpa_or_Mobile
  participant Ids as IdentityServer
  participant Gateway as YarpGateway
  participant Profile as IdentityService
  participant Api as DomainService
  participant Store as user_users_db

  User->>Spa: Open protected action
  Spa->>Ids: /connect/authorize client_id=blogopedia-user-spa
  Ids->>Ids: Show /user/account/login
  User->>Ids: Credentials against user_users_db
  Ids->>Store: Load user, roles, permissions
  Ids-->>Spa: Authorization code
  Spa->>Ids: /connect/token code plus PKCE
  Ids-->>Spa: access_token refresh_token id_token
  Spa->>Gateway: API call Bearer user token
  Gateway->>Gateway: Validate issuer audience tenant user permission
  Gateway->>Profile: Forward sub tenant email name roles permissions
  Profile->>Store: Read account and user details
  Profile->>Profile: Upsert user_profiles_db
  Profile-->>Spa: UserProfile
  Spa->>Gateway: Domain write
  Gateway->>Api: Forward identity context
  Api->>Api: Permission ownership tenant checks
  Api-->>Spa: Result or 401/403
```

Admin login is the same sequence with `blogopedia-admin-spa`, `/admin/account/login`, `admin_users_db`, and `tenant = admin`.

### Machine-to-machine workflow

```mermaid
sequenceDiagram
  participant Caller as ServiceOrWorker
  participant Ids as IdentityServer
  participant Target as InternalApi

  Caller->>Ids: POST /connect/token grant_type=client_credentials
  Ids->>Ids: Validate client secret and allowed scopes
  Ids-->>Caller: access_token
  Caller->>Target: Internal HTTP call Bearer machine token
  Target->>Target: Validate audience scope client_id
  Target-->>Caller: Internal payload
```

Rules:

- Every API-to-API HTTP call uses client credentials. Shared static API keys are not used.
- Gateway public routes never accept machine tokens.
- Internal routes are bound on the compose network and are not mapped through YARP.
- Workers obtain tokens from IdentityServer before calling internal APIs.
- MassTransit event consumption stays on RabbitMQ. HTTP hydration still uses client credentials.
- Identity Service reading a tenant user store is a database read, not a substitute for a machine token on HTTP calls.

### Account lifecycle

- User SPA / Mobile: register on the User login host → `USER` in `user_users_db`, with the `USER` permission map
- ADMIN grants or revokes `Content-Creator` on user-tenant accounts
- ADMIN creates admin-tenant accounts and assigns `Content-Manager` or `ADMIN`
- ADMIN can deactivate accounts in either tenant
- Content Manager can list and view user-tenant accounts; Content Manager cannot create staff, change roles, or deactivate accounts
- Password reset exists on the User login host. Admin accounts can use forgot/reset password on the Admin login host, and a signed-in admin changes their own password in the Admin Account Center with the current password or a code sent to email or a verified phone. ADMIN-initiated reset of another account stays an account-management write
- A signed-in admin manages their own phone number (SMS-verified) and 2FA (enable, disable, Email or SMS channel) in the Admin Account Center. Each change re-verifies with the current password or a fresh code
- Login 2FA, password change by code, phone verification, and 2FA enable/disable all use the same generated six-digit code pipeline: Identity Server generates the code, stores only its hash for five minutes, publishes `AdminSecurityCodeIssued` (or `AdminTwoFactorCodeIssued` for email login), and Notification Service delivers it by email or SMS. Authenticator apps, TOTP, and ASP.NET Identity token-provider codes are not used for these flows
- Deactivating an account in IdentityServer sets `isActive = false` on the matching profile through `AccountDeactivated`
- Role assignment changes the effective permission set on the next token refresh
- Identity Service directory reads the current roles and permissions from the tenant store, so admin screens show the store state even before the target user refreshes a token

## Editorial state machine

```mermaid
stateDiagram-v2
  [*] --> Draft
  Draft --> Submitted: CreatorSubmit
  Submitted --> InReview: ManagerOpen
  InReview --> Published: ManagerApprove
  InReview --> Rejected: ManagerReject
  Rejected --> Draft: CreatorRevise
  Published --> Unpublished: ManagerUnpublish
  Unpublished --> Submitted: CreatorResubmit
  Unpublished --> Published: ManagerRepublish
  Draft --> Draft: CreatorSave
```

Rules:

- Only the author (or Content Manager/ADMIN acting as editor) can change a `Draft`
- Submit requires title, body, category, and a `Ready` cover image
- Readers see only `Published` posts
- Creators see their own posts in any status
- Content Manager/ADMIN see all posts
- Unpublish immediately removes the post from public list, search, and comments-write

## End-to-end workflows

### A. Browse and read (Reader)

1. Client loads public settings from Settings Service
2. Client requests published posts from Content Service (cached)
3. List cards include author summary from Identity Service (by author ids) and engagement summary from Engagement Service
4. Opening a post: Content Service returns body; Media Service returns cover URL; Comment Service returns thread; Engagement Service records a view event
5. Search bar calls Search Service; results are self-contained cards

Anonymous browse does not require a token. Like, comment, and bookmark require User login and the matching permission.

### B. Create and submit (Content Creator)

1. Creator signs in on the User login page
2. Creator creates a draft in Content Service (`Draft`) when the token has `post:create`
3. Creator uploads cover via Media Service; Media Processor marks it `Ready`
4. Creator attaches `coverMediaId` on the draft
5. Creator submits; Content Service moves to `Submitted` and publishes `PostSubmitted`
6. Notification Dispatcher loads Content Manager and ADMIN ids from Identity Service internal API and notifies them
7. Audit Projector records the submit

### C. Review and publish (Content Manager)

1. Manager signs in on the Admin login page
2. Manager lists `Submitted`/`InReview` posts
3. Opening a review item moves it to `InReview`
4. Approve: status `Published`, `publishedAt` set, `PostPublished` emitted
5. Search Indexer upserts `blogopedia-posts`
6. Notification Dispatcher notifies the author (v1: author only)
7. Reject: status `Rejected`, reason required, `PostRejected` notifies author
8. Public feed and Search show only published work

### D. Comments and likes

1. On a published post, Reader creates a comment; `CommentCreated` notifies post author (and parent comment author if reply)
2. Like/unlike is idempotent per `(userId, postId)`
3. Bookmark is private to the user
4. Content Manager can hide a comment; hidden comments stay in the thread as a tombstone for replies

### E. Admin settings, staff, and normal users

1. ADMIN updates settings; `SettingsChanged` invalidates Redis cache
2. Content Manager and ADMIN open the **normal user list** (user-tenant Readers and Content Creators)
3. ADMIN opens the staff list (admin-tenant Content Managers and ADMINs)
4. ADMIN assigns roles and activates/deactivates accounts in IdentityServer
5. ADMIN reads audit trail filtered by actor, action, entity
6. Role assignment and permission maps live in the tenant user databases, not in an external directory
7. Identity Service builds the user and staff lists by reading those stores and joining profile rows

### F. Mobile parity

Mobile uses the User login page, user-tenant tokens, and the same User Gateway routes as User SPA. No mobile-specific domain service.

## Gateway routing contract

All Blogopedia business APIs are versioned under `/api/v1`. IdentityServer OIDC and login pages are **not** under `/api/v1` and are **not** proxied as Blogopedia APIs, except the ADMIN account-management writes listed below.

- `/api/v1/identity/**` → Identity Service, except `/api/v1/identity/admin/accounts/**`
- `/api/v1/identity/admin/accounts/**` → Identity Server account-management writes
- `/api/v1/content/**` → Content Service
- `/api/v1/media/**` → Media Service
- `/api/v1/comments/**` → Comment Service
- `/api/v1/engagement/**` → Engagement Service
- `/api/v1/search/**` → Search Service
- `/api/v1/notifications/**` → Notification Service
- `/api/v1/settings/**` → Settings Service
- `/api/v1/audit/**` → Audit Service
- `/api/v1/gateway/**` → Gateway management API, served by Gateway itself. Every route needs an admin-tenant token and a `gateway-*` permission: `gateway-config:read` for reads, `gateway-api:manage` for APIs, routes, clusters, and import, `gateway-subscription:manage` for subscriptions
- `/health` → Gateway liveness

The domain routes above are onboarded APIs: rows in `gateway_db` that a background job loads into YARP. An onboarded API with `subscriptionRequired = true` also needs the `X-Blogopedia-Subscription-Key` header. Gateway strips that header before proxying and forwards `X-Blogopedia-Subscription-Id` instead. Key failures use the common error envelope:

- `401 gateway.subscription_key_missing` — the header is absent
- `401 gateway.subscription_key_invalid` — no subscription has that key
- `403 gateway.subscription_not_authorized` — the subscription is suspended, revoked, expired, or does not include this API
- `429 gateway.rate_limited` — a named rate limiter rejected the request

The subscription key is an extra gate, not a replacement for the user token. Routes that need a token still validate it.

IdentityServer public endpoints (separate host/port):

- `/.well-known/openid-configuration`
- `/connect/authorize`
- `/connect/token`
- `/connect/userinfo`
- `/connect/endsession`
- `/connect/revocation`
- `/user/account/login`, `/user/account/register`, `/user/account/logout`
- `/admin/account/login`, `/admin/account/login-with-2fa`, `/admin/account/forgot-password`, `/admin/account/reset-password`, `/admin/account/logout`
- `/admin/account/manage`, `/admin/account/manage/change-password`, `/admin/account/manage/phone`, `/admin/account/manage/two-factor` (signed-in admin-tenant session only)

Public GET routes (published content, search, public settings, ready media for published posts) allow anonymous read. All writes require a valid user access token. Admin routes require an admin-tenant token and the permission for that route. Creator write routes require a user-tenant token and the matching creator permission. Role names remain on the token; Gateway does not treat role presence as sufficient without the permission.

Common error envelope:

```json
{
  "traceId": "string",
  "code": "string",
  "message": "string",
  "details": [{ "field": "string", "issue": "string" }]
}
```

Common paging query: `page` (1-based), `pageSize` (default from settings, max 50), `sort`.

Paged response:

```json
{
  "items": [],
  "page": 1,
  "pageSize": 20,
  "totalCount": 0
}
```

Identity context forwarded by Gateway to domain services after token validation:

- `userId` (IdentityServer `sub`)
- `tenant` (`user` | `admin`)
- `email`
- `displayName`
- `roles[]`
- `permissions[]`
- `clientId`

Domain services re-check permission, tenant, and ownership. They do not trust Gateway as the only authorization step.

---

## Identity Server contracts

### Models

**Tenant**: `user | admin`

**UserTenantRole**: `USER | Content-Creator`

**AdminTenantRole**: `Content-Manager | ADMIN`

**Permission**
- `permissionId: string`
- `name: string`
- `description: string`
- `category: string`
- `isSystemPermission: bool`

**Role**
- `roleId: string`
- `name: string`
- `description: string`
- `isSystemRole: bool`
- `permissions: string[]`

**IdentityAccount**
- `userId: string`
- `tenant: Tenant`
- `email: string`
- `userName: string`
- `displayName: string`
- `roles: string[]`
- `permissions: string[]`
- `isActive: bool`
- `emailConfirmed: bool`
- `lockoutEnd: datetime | null`
- `createdAt`, `lastLoginAt`

**RegisterUserRequest**
- `email`, `userName`, `password`, `displayName`

**CreateStaffRequest** (ADMIN)
- `email`, `userName`, `password`, `displayName`, `roles: AdminTenantRole[]`

**SetRolesRequest**
- `roles: string[]`

**TokenResponse** (OIDC standard)
- `access_token`, `token_type`, `expires_in`, `refresh_token`, `id_token`, `scope`

**ClientCredentialsRequest**
- `grant_type=client_credentials`
- `client_id`, `client_secret`
- `scope` (space-separated internal scopes)

### Interactive / OIDC contract

- `GET /connect/authorize` — starts login; `client_id` selects tenant, user store, and login page
- `POST /connect/token` — `authorization_code` + PKCE, `refresh_token`, or `client_credentials`
- `GET /connect/userinfo` — user claims for a user access token, including roles and permissions
- `GET /connect/endsession` — logout; post-logout redirect returns to the calling SPA or Mobile
- User pages: login, register, forgot password, logout
- Admin pages: login, 2FA challenge, forgot/reset password, logout
- Admin Account Center pages (signed-in admin only): overview, change password, phone verification, 2FA settings
- ADMIN-initiated password reset of another account stays an account-management write

### Internal directory contract

Identity Service is the directory reader. It loads `IdentityAccount` rows from the tenant user stores. Workers and other services continue to call Identity Service internals, not the user stores.

Identity Server may keep a narrow internal read for its own management checks:

- `GET /internal/v1/accounts/{tenant}/{userId}` — `IdentityAccount` for Identity Server management verification
- These internals still require client credentials and scope `identity.internal`
- Identity Service directory, author hydration, and recipient lookup do not call this route

### Admin account management contract

These IdentityServer management endpoints require an admin-tenant user token with the matching permission (`staff:manage`, `account:assign-roles`, `account:activate`, `account:reset-password`). Gateway exposes them under `/api/v1/identity/admin/accounts/**` by proxying to Identity Server so Admin SPA still has one API origin after login.

- `POST /api/v1/identity/admin/accounts/staff` — create admin-tenant account (`staff:manage`)
- `PATCH /api/v1/identity/admin/accounts/{tenant}/{userId}/roles` — body `SetRolesRequest` (`account:assign-roles`)
- `PATCH /api/v1/identity/admin/accounts/{tenant}/{userId}/active` — body `{ isActive }` (`account:activate`)
- `POST /api/v1/identity/admin/accounts/{tenant}/{userId}/reset-password` — ADMIN initiated reset (`account:reset-password`)

Content Manager cannot call these write endpoints. After a successful write, Identity Server emits the account event. Identity Service then re-reads the store on the next directory or `/me` request.

### Events

- `AccountRegistered { userId, tenant, email, roles, permissions, occurredAt }`
- `AccountRolesChanged { userId, tenant, roles, permissions, occurredAt }`
- `AccountDeactivated { userId, tenant, occurredAt }`
- `AccountActivated { userId, tenant, occurredAt }`
- `AccountLoggedIn { userId, tenant, clientId, occurredAt }`

`permissions` on these events is the effective set after the write. Existing consumers that only read `roles` stay compatible.

Admin security delivery events (consumed by Notification Service):

- `AdminTwoFactorCodeIssued { accountId, tenant, email, displayName, code, expiresAt }` — email login code
- `AdminPasswordResetRequested { accountId, tenant, email, displayName, resetUrl, expiresAt }`
- `AdminSecurityCodeIssued { accountId, tenant, purpose, channel, email?, phoneNumber?, displayName, code, expiresAt }` — `purpose` is `Login`, `PasswordChange`, `PhoneVerify`, or `TwoFactorToggle`; `channel` is `Email` or `Sms`
- `AdminAccountSecurityChanged { accountId, tenant, change, email, occurredAt }` — `change` is `PasswordChanged`, `PhoneVerified`, `TwoFactorEnabled`, `TwoFactorDisabled`, or `TwoFactorChannelChanged`; drives a security-notice email

All of these also carry `eventId`, `occurredAt`, and `correlationId`.

Identity Service consumes these events to keep profile `isActive`, `roles`, `permissions`, and display seed data aligned. It may also refresh those fields by re-reading the user store.

---

## Identity Service

Identity Service is the profile and directory API. It sits beside Identity Server, not inside it.

### Store usage

Identity Server remains the only writer and migrator of `user_users_db` and `admin_users_db`. Identity Service is the only other process allowed to open those databases, and only for reads.

Read projection used by Identity Service:

- account id, tenant, email, userName, display name seed
- roles and effective permissions from role and role-permission tables
- `isActive`, `emailConfirmed`, `lockoutEnd`, `createdAt`, `lastLoginAt`

Identity Service query rules:

- select by `tenant` + `userId`, or list by tenant with `q`, `role`, `isActive`, paging
- compute permissions from the role map when composing `IdentityAccount`
- never select password hash, security stamp, two-factor secrets, or token tables
- never insert, update, or delete Identity rows
- never share an Identity DbContext with Identity Server; Identity Service uses a read-only store adapter over the same tables

Profile fields that Blogopedia owns stay in `user_profiles_db` and `admin_profiles_db`. Blogsphere stores bio and avatar on the Identity user; Blogopedia keeps those fields in Identity Service so Media Service remains the owner of avatar binaries and Identity Server stays an authentication host.

### Models

**UserProfile**
- `userId: string` (IdentityServer `sub`)
- `tenant: user | admin`
- `email: string`
- `userName: string`
- `displayName: string`
- `bio: string | null`
- `avatarMediaId: string | null`
- `roles: string[]`
- `permissions: string[]`
- `createdAt`, `updatedAt`, `lastSeenAt`
- `isActive: bool`

**AuthorCard** (user tenant only)
- `userId`, `displayName`, `bio`, `avatarUrl`, `postCount`

**UserDirectoryRow** (normal users)
- `UserProfile` plus `roleNames`, `lastLoginAt`, `lockoutEnd`

**StaffDirectoryRow**
- `userId`, `email`, `displayName`, `roles`, `permissions`, `isActive`, `lastLoginAt`

### HTTP contract

- `GET /api/v1/identity/me` — user or admin token with `profile:read-own`; returns `UserProfile` for the caller’s tenant, with account fields from the matching user store
- `PUT /api/v1/identity/me` — body `{ displayName, bio, avatarMediaId }`; requires `profile:update-own`
- `GET /api/v1/identity/authors/{userId}` — public `AuthorCard` from `user_profiles_db`
- `POST /api/v1/identity/authors/batch` — body `{ userIds: string[] }`; public; returns `AuthorCard[]`
- `GET /api/v1/identity/admin/users` — admin-tenant token with `user:list`; lists **normal user-tenant accounts**; query `q`, `role` (`USER` | `Content-Creator`), `isActive`, paging; returns paged `UserDirectoryRow`
- `GET /api/v1/identity/admin/users/{userId}` — `user:read`; one normal user
- `GET /api/v1/identity/admin/staff` — `staff:list`; lists admin-tenant staff
- `GET /api/v1/identity/admin/staff/{userId}` — `staff:list`
- `GET /api/v1/identity/admin/permissions` — `staff:list` or `account:assign-roles`; returns the permission catalog for a query `tenant`
- `GET /api/v1/identity/admin/roles` — same permission; returns roles and mapped permissions for a query `tenant`

Directory GETs compose Identity Service profile rows with user-store account rows. If a profile row is missing, Identity Service still returns the store account and creates the profile on the next `/me` for that user.

### Internal HTTP contract (client credentials, scope `identity.internal`)

- `GET /internal/v1/identity/authors/{userId}` — author card for Search Indexer
- `POST /internal/v1/identity/authors/batch` — body `{ userIds[] }`
- `GET /internal/v1/identity/recipients` — query `tenant=admin`, `role=Content-Manager|ADMIN`; returns `{ userId, tenant }[]` for Notification Dispatcher
- Recipient lookup reads active admin-store users by role. It does not open Identity Server HTTP directory APIs.

### Events

- `UserProfileUpserted { userId, tenant, displayName, roles, permissions, occurredAt }`
- `UserDeactivated { userId, tenant, occurredAt }`

`permissions` on `UserProfileUpserted` is additive. Search Indexer can continue to consume `displayName` only.

---

## Content Service

### Models

**PostStatus**: `Draft | Submitted | InReview | Rejected | Published | Unpublished`

**Post**
- `postId: guid`
- `slug: string`
- `title: string`
- `summary: string`
- `bodyMarkdown: string`
- `authorId: string` (user-tenant `sub`)
- `categoryId: guid`
- `tagIds: guid[]`
- `coverMediaId: string | null`
- `attachmentMediaIds: string[]`
- `status: PostStatus`
- `rejectReason: string | null`
- `isFeatured: bool`
- `createdAt`, `updatedAt`, `submittedAt`, `publishedAt`, `unpublishedAt`

**PostCard** (list)
- `postId`, `slug`, `title`, `summary`, `authorId`, `category`, `tags`, `coverMediaId`, `publishedAt`, `isFeatured`

**PostDetail**
- `Post` plus `category`, `tags`

**Category**
- `categoryId`, `name`, `slug`, `description`, `isActive`

**Tag**
- `tagId`, `name`, `slug`

**ReviewDecision**
- `decision: Approve | Reject`
- `reason: string | null` (required on Reject)

### HTTP contract — public / reader

- `GET /api/v1/content/posts` — published cards; query `category`, `tag`, `authorId`, `featured`, paging
- `GET /api/v1/content/posts/{slug}` — published `PostDetail`
- `GET /api/v1/content/categories` — active categories
- `GET /api/v1/content/tags` — tags

### HTTP contract — creator workspace

Requires user-tenant token.

- `POST /api/v1/content/me/posts` — `post:create`; create draft; body `{ title, summary, bodyMarkdown, categoryId, tagIds }`
- `GET /api/v1/content/me/posts` — `post:read-own`; own posts; query `status`, paging
- `GET /api/v1/content/me/posts/{postId}` — `post:read-own`; own post any status
- `PUT /api/v1/content/me/posts/{postId}` — `post:update-own`; update own `Draft` or `Rejected` or `Unpublished`
- `POST /api/v1/content/me/posts/{postId}/cover` — `post:update-own`; body `{ coverMediaId }`
- `POST /api/v1/content/me/posts/{postId}/attachments` — `post:update-own`; body `{ mediaIds: string[] }`
- `POST /api/v1/content/me/posts/{postId}/submit` — `post:submit`; `Draft|Unpublished` → `Submitted`
- `DELETE /api/v1/content/me/posts/{postId}` — `post:delete-own-draft`; delete own `Draft` only

### HTTP contract — manager / admin

Requires admin-tenant token.

- `GET /api/v1/content/admin/posts` — `post:read-any`; all posts; query `status`, `authorId`, `q`, paging
- `GET /api/v1/content/admin/posts/{postId}` — `post:read-any`; full post
- `PUT /api/v1/content/admin/posts/{postId}` — `post:update-any`; manager edit of content fields
- `POST /api/v1/content/admin/posts/{postId}/open-review` — `post:review`; `Submitted` → `InReview`
- `POST /api/v1/content/admin/posts/{postId}/review` — `post:review` plus `post:publish` on Approve; body `ReviewDecision`
- `POST /api/v1/content/admin/posts/{postId}/unpublish` — `post:unpublish`
- `POST /api/v1/content/admin/posts/{postId}/republish` — `post:publish`
- `POST /api/v1/content/admin/posts/{postId}/feature` — `post:feature`; body `{ isFeatured }`
- `POST /api/v1/content/admin/categories` / `PUT .../{categoryId}` / `PATCH .../{categoryId}` `{ isActive }` — `category:manage`
- `POST /api/v1/content/admin/tags` / `PUT .../{tagId}` — `tag:manage`
- `GET /api/v1/content/admin/posts/review-queue` — `post:read-any`; `Submitted` and `InReview`

### Internal HTTP contract (scope `content.internal`)

- `GET /internal/v1/content/posts/{postId}/publication` — `{ postId, status, authorId, slug }` for Comment, Engagement, and Media services

### Events

- `PostCreated { postId, authorId, status }`
- `PostUpdated { postId, authorId, status, title, slug }`
- `PostSubmitted { postId, authorId, title, submittedAt }`
- `PostPublished { postId, authorId, slug, title, summary, categoryId, tagIds, coverMediaId, publishedAt }`
- `PostRejected { postId, authorId, reason, rejectedBy }`
- `PostUnpublished { postId, slug }`
- `PostDeleted { postId, slug }`
- `CategoryChanged { categoryId }`
- `TagChanged { tagId }`

---

## Media Service

### Models

**MediaStatus**: `Uploaded | Processing | Ready | Failed`

**MediaKind**: `Cover | Attachment | Avatar`

**MediaAsset**
- `mediaId: string`
- `ownerId: string`
- `ownerTenant: user | admin`
- `kind: MediaKind`
- `fileName: string`
- `contentType: string`
- `sizeBytes: long`
- `status: MediaStatus`
- `originalUrl: string`
- `thumbnailUrl: string | null`
- `coverUrl: string | null`
- `width`, `height`
- `createdAt`, `processedAt`
- `failureReason: string | null`

Allowed cover types: `image/jpeg`, `image/png`, `image/webp`. Max cover size 5 MB. Attachments also allow `application/pdf` up to 10 MB.

### HTTP contract

- `POST /api/v1/media` — multipart `file`, `kind`; `media:upload-own` for owner uploads, including any authenticated user uploading `Avatar`; manager uploads use the same owner rule on their admin-tenant account
- `GET /api/v1/media/{mediaId}` — metadata; public if attached to a published post or is a public avatar; otherwise owner/manager
- `GET /api/v1/media/{mediaId}/file` — binary/redirect; same access rule
- `GET /api/v1/media/{mediaId}/thumbnail`
- `DELETE /api/v1/media/{mediaId}` — owner if not referenced by a published post; manager with `media:manage` always
- `GET /api/v1/media/admin` — `media:manage`; query `ownerId`, `status`, paging

### Internal HTTP contract (scope `media.internal`)

- `GET /internal/v1/media/{mediaId}` — worker/service metadata
- `PATCH /internal/v1/media/{mediaId}/processing` — Media Processor sets `Ready` or `Failed`

### Events

- `MediaUploaded { mediaId, ownerId, ownerTenant, kind, contentType }`
- `MediaProcessed { mediaId, thumbnailUrl, coverUrl, width, height }`
- `MediaProcessingFailed { mediaId, reason }`
- `MediaDeleted { mediaId }`

---

## Comment Service

### Models

**CommentStatus**: `Visible | Hidden | Deleted`

**Comment**
- `commentId: string`
- `postId: guid`
- `authorId: string`
- `authorTenant: user | admin`
- `parentCommentId: string | null`
- `body: string` (max 2000)
- `status: CommentStatus`
- `createdAt`, `updatedAt`
- `moderatedBy: string | null`
- `moderationReason: string | null`

**CommentThreadItem**
- `Comment` plus `replies: CommentThreadItem[]` (one reply level in v1; deeper replies flatten under the root)

### HTTP contract

- `GET /api/v1/comments/posts/{postId}` — public for published posts; returns visible comments; hidden shown as tombstone without body
- `POST /api/v1/comments/posts/{postId}` — user-tenant token with `comment:write`; body `{ body, parentCommentId }`; only if post is Published and comments enabled
- `PUT /api/v1/comments/{commentId}` — `comment:update-own`; author; body `{ body }`
- `DELETE /api/v1/comments/{commentId}` — `comment:delete-own`; author soft-delete
- `GET /api/v1/comments/admin` — `comment:moderate`; query `postId`, `status`, `authorId`, paging
- `POST /api/v1/comments/admin/{commentId}/hide` — `comment:moderate`; body `{ reason }`
- `POST /api/v1/comments/admin/{commentId}/restore` — `comment:moderate`

### Events

- `CommentCreated { commentId, postId, authorId, parentCommentId, postAuthorId }`
- `CommentUpdated { commentId, postId }`
- `CommentHidden { commentId, postId, moderatedBy, reason }`
- `CommentDeleted { commentId, postId }`

---

## Engagement Service

### Models

**Like**
- `userId`, `postId`, `createdAt`

**Bookmark**
- `userId`, `postId`, `createdAt`

**PostEngagementSummary**
- `postId`
- `likeCount`
- `viewCount`
- `commentCount` (denormalized from comment events)
- `likedByMe: bool`
- `bookmarkedByMe: bool`

**EngagementBatchRequest**
- `postIds: guid[]`

### HTTP contract

- `GET /api/v1/engagement/posts/{postId}` — summary; `likedByMe`/`bookmarkedByMe` false when anonymous
- `POST /api/v1/engagement/posts/summaries` — body `EngagementBatchRequest`; list cards
- `POST /api/v1/engagement/posts/{postId}/like` — user-tenant token with `like:write`; idempotent
- `DELETE /api/v1/engagement/posts/{postId}/like` — user-tenant token with `like:write`
- `POST /api/v1/engagement/posts/{postId}/bookmark` — user-tenant token with `bookmark:write`
- `DELETE /api/v1/engagement/posts/{postId}/bookmark` — user-tenant token with `bookmark:write`
- `GET /api/v1/engagement/me/bookmarks` — user-tenant token with `bookmark:write`; paging of `postId` + `createdAt`
- `POST /api/v1/engagement/posts/{postId}/view` — anonymous allowed; no PII required; returns 202
- `GET /api/v1/engagement/admin/posts/{postId}` — `engagement:read-admin`; raw counts

### Events

- `PostLiked { postId, userId }`
- `PostUnliked { postId, userId }`
- `PostBookmarked { postId, userId }`
- `PostViewed { postId, viewedAt }`
- `EngagementCountsFlushed { postId, likeCount, viewCount, commentCount }`

---

## Search Service

### Models

**SearchPostDocument** (index `blogopedia-posts`)
- `postId`, `slug`, `title`, `summary`, `bodyText` (markdown stripped)
- `authorId`, `authorName`
- `categorySlug`, `categoryName`
- `tagSlugs[]`, `tagNames[]`
- `coverMediaId`, `publishedAt`
- `likeCount`, `viewCount` (eventual)

**SearchHit**
- card fields plus `score`, `highlights: { title?, summary?, body? }`

**SearchQuery**
- `q: string`
- `category`, `tag`, `authorId`
- `sort: relevance | newest | popular`
- paging

### HTTP contract

- `GET /api/v1/search/posts` — public; query `SearchQuery`; returns paged `SearchHit`
- `GET /api/v1/search/suggest` — public; query `q` (min 2 chars); returns up to 8 title suggestions

Search Service does not accept writes. Index updates are worker-only.

### Consumed events (via Search Indexer Worker)

- `PostPublished` → upsert document (hydrate author name from Identity Service internal API and tags/category names)
- `PostUpdated` when status is Published → upsert
- `PostUnpublished`, `PostDeleted` → delete document
- `MediaProcessed` → refresh cover fields if this media is the published cover
- `UserProfileUpserted` when `tenant = user` → update `authorName` on that author’s documents
- `EngagementCountsFlushed` → update counts used by popular sort

---

## Notification Service

### Models

**NotificationType**
- `PostSubmitted`
- `PostPublished`
- `PostRejected`
- `CommentOnPost`
- `ReplyToComment`
- `PostUnpublished`

**Notification**
- `notificationId: string`
- `userId: string`
- `tenant: user | admin`
- `type: NotificationType`
- `title: string`
- `body: string`
- `entityType: Post | Comment`
- `entityId: string`
- `isRead: bool`
- `createdAt`

**UnreadCount**
- `count: int`

### Email pipeline (current slice)

- Identity Server publishes `AdminTwoFactorCodeIssued` and `AdminPasswordResetRequested`
- The Admin Account Center slice adds `AdminSecurityCodeIssued` and `AdminAccountSecurityChanged`
- Notification Service consumes those events from RabbitMQ through MassTransit
- HTML templates live in blob storage and use `[placeholder]` tokens
- History lives in table storage with status `Pending`, `Failed`, `Sent`, or `Dead`
- Delivery uses pluggable `IEmailSender`. The first provider is Mailtrap SMTP from configuration
- A retry loop resends unsent history after SMTP or template failure
- SMS delivery uses pluggable `ISmsSender`. The first provider is Mailtrap SMS from configuration, with a Development logging sender as fallback. `AdminSecurityCodeIssued` routes to email or SMS by `channel`, and history records the channel
- Reserved inbox HTTP routes below stay unimplemented until the Mongo inbox slice

### HTTP contract

- `GET /api/v1/notifications` — auth with `notification:read-own`; own inbox for caller `userId` + `tenant`; query `unreadOnly`, paging
- `GET /api/v1/notifications/unread-count` — auth with `notification:read-own`
- `POST /api/v1/notifications/{notificationId}/read` — auth with `notification:read-own`; owner only
- `POST /api/v1/notifications/read-all` — auth with `notification:read-own`

### Recipient rules (dispatcher)

- `PostSubmitted` → all admin-tenant users with role `Content-Manager` or `ADMIN` (Identity Service store read through the internal recipients API)
- `PostPublished` / `PostRejected` / `PostUnpublished` → post author (`tenant = user`)
- `CommentCreated` with no parent → post author, unless commenter is the author
- `CommentCreated` with parent → parent comment author, unless same user

Inbox v1 remains in-app only. Identity email for admin 2FA and password reset is in the current notification slice. Admin security SMS joins with the Admin Account Center slice. Push stays deferred.

---

## Settings Service

### Models

**PublicSettings**
- `siteName`, `tagline`
- `commentsEnabled: bool`
- `likesEnabled: bool`
- `maintenanceMode: bool`
- `defaultPageSize: int`
- `featuredPostIds: guid[]`

**AdminSettings**
- `PublicSettings` plus `allowCreatorSubmissions: bool`, `maxCoverSizeBytes`, `updatedAt`, `updatedBy`

### HTTP contract

- `GET /api/v1/settings/public` — public `PublicSettings`
- `GET /api/v1/settings/admin` — `settings:read`
- `PUT /api/v1/settings/admin` — `settings:update`; body `AdminSettings` writable fields

### Events

- `SettingsChanged { changedKeys[], updatedBy, occurredAt }`

When `maintenanceMode` is true, Gateway returns 503 for non-admin writes and public mutating calls; admin-tenant calls, IdentityServer, and health remain available.

---

## Audit Service

### Models

**AuditRecord**
- `auditId: guid`
- `occurredAt`
- `actorId: string | null`
- `actorTenant: user | admin | null`
- `action: string` (event type)
- `entityType: string`
- `entityId: string`
- `summary: string`
- `payload: object` (event body)

### HTTP contract

- `GET /api/v1/audit/admin/records` — `audit:read`; query `actorId`, `entityType`, `entityId`, `action`, `from`, `to`, paging

Audit Service is query-only. Writes come from Audit Projector Worker.

---

## Cross-service read composition

List/detail pages need data from several services. Clients compose after Gateway calls; there is no BFF aggregator in v1. Those browser calls use the user access token when the caller is signed in.

Recommended User post-detail sequence:

```mermaid
sequenceDiagram
  participant Client
  participant Gateway
  participant Content
  participant Identity
  participant Media
  participant Comments
  participant Engagement

  Client->>Gateway: GET content/posts/slug
  Gateway->>Content: published PostDetail
  Content-->>Client: post
  Client->>Gateway: POST identity/authors/batch
  Client->>Gateway: GET media/coverMediaId
  Client->>Gateway: GET comments/posts/postId
  Client->>Gateway: GET engagement/posts/postId
  Client->>Gateway: POST engagement/posts/postId/view
```

Search results are self-contained cards from Search Service, so the search page does not fan out per hit.

Server-side fan-out (publication checks, author hydration, manager recipient lookup) uses client credentials, not the end-user token.

### BFF decision

- **Aggregation BFF — not used in v1**: screens stay within two HTTP rounds through Gateway via batch endpoints (`POST /api/v1/identity/authors/batch`, `POST /api/v1/engagement/posts/batch`) and event-projected read models (Search cards, Engagement summaries). Client-side composition also keeps per-widget permission gating in one place on Admin SPA. Revisit only if:
  1. a screen still needs more than two sequential round-trips after batching,
  2. Mobile misses latency or payload budgets on cellular networks,
  3. User SPA and Mobile begin duplicating non-trivial read composition logic, or
  4. SSR is adopted for public post SEO (the SSR host then becomes the natural User-side BFF).
- **Security BFF (confidential OIDC client + `HttpOnly` cookie session)**:
  - **User SPA and Mobile — not used**: User SPA uses Authorization Code + PKCE with one-time rotating refresh tokens over low-privilege user tokens; Mobile is native and uses system-browser PKCE, so a cookie BFF does not apply.
  - **Admin SPA — harden first, decide before rendering user-authored post bodies**: Admin tokens carry high-impact permissions (`account:assign-roles`, `account:activate`, `staff:manage`, `settings:update`) while the review queue and manager post editor render untrusted user-tenant content. Before connecting real post bodies to Admin SPA, enforce strict CSP + Trusted Types, sanitize rendered Markdown, keep admin access-token and absolute refresh-token lifetimes short, and decide whether to add an Admin-only security BFF for defense in depth.
  - **Shape if Admin security BFF is adopted**: serves Admin SPA from its own origin, replaces public `blogopedia-admin-spa` with a confidential client registered in the Identity console, stores tokens server-side behind an `HttpOnly` `SameSite` cookie, and forwards `/api/v1/**` to Gateway with the bearer token. Gateway routes, YARP policies, and downstream permission checks stay unchanged. Confirm Duende.BFF licensing before choosing Duende.BFF over custom OIDC cookie + YARP token forwarding.

## Event catalog (MassTransit)

Producers and consumers:

- IdentityServer → account events → Identity Service, Audit Projector
- IdentityServer → `AdminTwoFactorCodeIssued`, `AdminPasswordResetRequested`, `AdminSecurityCodeIssued`, `AdminAccountSecurityChanged` → Notification Service
- Identity Service → `UserProfileUpserted`, `UserDeactivated` → Search Indexer, Audit Projector
- Content Service → post/category/tag events → Search Indexer, Notification Dispatcher, Audit Projector, Engagement Aggregator (comment counts stay in Engagement via comment events)
- Media Service / Media Processor → media events → Search Indexer, Audit Projector
- Comment Service → comment events → Notification Dispatcher, Engagement Aggregator, Audit Projector
- Engagement Service → like/view/flush events → Search Indexer (counts), Audit Projector
- Settings Service → `SettingsChanged` → cache invalidation in services that cache settings, Audit Projector

All events include `eventId`, `occurredAt`, `correlationId`. Events are not a substitute for machine tokens on HTTP calls.

## Data ownership

Postgres databases (one Postgres server, separate databases):

- IdentityServer configuration: `ids_config_db`
- IdentityServer operational grants/tokens: `ids_operational_db`
- User-tenant accounts, roles, and permissions: `user_users_db`
- Admin-tenant accounts, roles, and permissions: `admin_users_db`
- User-tenant Blogopedia profiles: `user_profiles_db`
- Admin-tenant Blogopedia profiles: `admin_profiles_db`
- Posts, categories, tags, review state: `content_db`
- Likes, bookmarks, durable counters: `engagement_db`
- Settings: `settings_db`
- Audit: `audit_db`
- Gateway APIs, routes, clusters, subscriptions, hashed keys, and config version: `gateway_db` (Gateway only)

Other stores:

- Comments: MongoDB `comment_db`
- Notifications inbox: MongoDB `notification_db`
- Notification email history and HTML templates: Azure Table Storage and Azure Blob Storage, emulated locally by Azurite
- Media binaries and metadata: MongoDB `media_db`
- Search documents: Elasticsearch `blogopedia-posts`
- Application logs: Elasticsearch log indices, one index pattern per process
- Hot cache and counters: Redis
- Traces: Jaeger, fed by OpenTelemetry OTLP from each host and worker

Each service owns its store. Identity Server is the only **writer** and migrator of `ids_config_db`, `ids_operational_db`, `user_users_db`, and `admin_users_db`. Identity Service is the only process that opens `user_profiles_db` and `admin_profiles_db`. Identity Service is also a **read-only** consumer of the two tenant user stores so profile and directory APIs can load account and user details without turning Identity Server into a directory service.

No other domain service or worker opens the tenant user stores. Those callers use Identity Service HTTP. No shared tables. Cross-service references use ids (`userId`, `tenant`, `postId`, `mediaId`). Password hashes and grant data stay inside Identity Server.

This read exception is limited to Identity Service because that service is the identity-facing product API already split from Identity Server in the present solution. It keeps Blogsphere’s dual user-store idea, while leaving Blogopedia profile data in Identity Service.

## What is deferred

- Push notifications
- Editorial and comment email fan-out
- In-app notification inbox HTTP APIs
- Follow graph / personalized feed
- Multi-level nested comments beyond one reply level
- Object storage outside Mongo GridFS for media binaries. Notification HTML templates use Azure Blob Storage.
- BFF services: aggregation BFF (only if triggered by the criteria under Cross-service read composition) and optional Admin-only security BFF (decided before Admin SPA renders user-authored post bodies)
- External social login providers
- User-tenant two-factor authentication (admin 2FA is delivered; see the [Identity Server tracker](identity-server-implementation-plan.md))
- Authenticator apps and recovery codes
- Per-user permission overrides
- Custom roles beyond `USER`, `Content-Creator`, `Content-Manager`, `ADMIN`, `Identity-Admin`, and `Gateway-Admin`
- ADMIN UI to edit role-permission maps; v1 seeds system maps and assigns roles only
- Multi-instance Gateway: distributed rate limiting, output cache, and config change notification (Redis or a broker). v1 runs one Gateway and polls `gateway_db`
- Subscription usage analytics, quotas, and self-service key requests

## Present solution layout

This is the layout already scaffolded in the repo. Later implementation stays inside it.

- `src/backend/Blogopedia.Backend.sln`
- `src/backend/shared/Blogopedia.Contracts`, `Blogopedia.Observability`, `Blogopedia.Hosting`
- `src/backend/identity-server` — `IdentityServer.Host`, `IdentityServer.Tests`; Areas/User and Areas/Admin reserved for the two login hosts
- `src/backend/gateway` — `Gateway.Api`, `Gateway.Tests`
- `src/backend/services/identity-service` — Api / Application / Domain / Infrastructure plus Tests
- `src/backend/services/content`, `media`, `comments`, `engagement`, `search`, `notifications`, `settings`, `audit`
- `src/backend/workers/search-indexer-worker`, `notification-dispatcher-worker`, `media-processor-worker`, `engagement-aggregator-worker`, `audit-projector-worker`
- `src/webapps/admin-spa`, `src/webapps/user-spa`, `src/webapps/gateway-spa`, `src/webapps/design-system`
- `deploy/docker-compose.yml` — IdentityServer, Gateway, services, workers, clients, Postgres, MongoDB, Redis, RabbitMQ, Azurite, Elasticsearch, Jaeger

Identity Server stays a Duende host project, not a domain-service 4-layer API. Identity Service stays the 4-layer domain API that reads the user stores and owns profile data. Mobile remains a later client.

Identity Server delivery status and the next slices are tracked in [`identity-server-implementation-plan.md`](identity-server-implementation-plan.md). The next Identity Server slice is the Admin Account Center.
