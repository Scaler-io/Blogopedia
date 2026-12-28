# Blogopedia Service Catalog and Contracts

This plan defines **what services exist**, **who uses them**, **how they collaborate**, and **the contracts and models** for **Blogopedia**. Implementation details (code and library wiring) stay out of scope. Authentication is owned by **Duende IdentityServer**. There are two login tenants, two login pages, two ASP.NET Identity user stores, role assignment plus permission maps, and client-credentials tokens for every machine-to-machine call.

The present solution already splits **Identity Server** (`src/backend/identity-server`) from **Identity Service** (`src/backend/services/identity-service`). This plan keeps that split. Identity Server is the OIDC host and the writer of tenant user stores. Identity Service is the Gateway-facing profile and directory API, and it reads those user stores for account and user details.

## Delivery tracking

This document is the architecture and contract source. Slice status, completed work, next todos, and deferred items live in the delivery trackers below. Update the matching tracker when a slice changes. From the feature roadmap onwards, work is delivered feature by feature (see [Feature roadmap](#feature-roadmap)).

- Shared libraries: [`shared-libraries-implementation-plan.md`](shared-libraries-implementation-plan.md) — `Blogopedia.Contracts`, `Blogopedia.Observability`, `Blogopedia.Hosting`
- Identity Server: [`identity-server-implementation-plan.md`](identity-server-implementation-plan.md) — admin tenant, auth UX, email delivery, Admin Account Center, Identity console, user tenant, account write APIs
- Notification Service: [`notification-implementation-plan.md`](notification-implementation-plan.md) — identity email and SMS, later inbox and dispatcher
- User web: [`user-web-implementation-plan.md`](user-web-implementation-plan.md) — Next.js app replacing the Angular User SPA scaffold: SSR, SEO, server-side OIDC session, Redux Toolkit
- Gateway control plane: [`gateway-implementation-plan.md`](gateway-implementation-plan.md) — YARP config in `gateway_db`, management API, OpenAPI import, subscription keys, Gateway SPA
- Admin SPA (`src/webapps/admin-spa`): dashboard shell, tracked below

### Completed so far

Status as of 28 Dec 2026.

| Area | Delivered |
|---|---|
| Shared libraries | `Blogopedia.Contracts` (envelopes, `Result<T>`, `ApiError`, paging, roles, permissions, client ids, header names, event contracts), `Blogopedia.Observability` (Serilog `Here()`, Elasticsearch sink, OpenTelemetry to Jaeger), `Blogopedia.Hosting` (`AddBlogopediaHost`, `AddBlogopediaWorkerHost`, API versioning, OpenAPI/Swagger, health, correlation, exception middleware, MassTransit RabbitMQ, domain-API JWT policies, machine-token internals, client-credentials `HttpClient` handler, Redis cache registration). Every host and worker boots through them. Domain APIs and workers opt into the F01 kit when their first endpoints land |
| Identity Server: admin tenant | Duende 8.1 on Postgres (`ids_config_db`, `ids_operational_db`, `admin_users_db`), admin login, generated six-digit 2FA, forgot and reset password, seeder for admin roles, permission maps, and bootstrap accounts, access tokens with `tenant`, `role`, and `permission` |
| Identity Server: Admin Account Center | Change password, SMS phone verification, 2FA enable, disable, and channel switch through the shared `AdminSecurityCodeService` |
| Identity Server: Identity console | `Identity-Admin` role and `identity-*` permissions; clients, grant types, scopes, API and identity resources, and show-once secrets at `/admin/identity/**` with step-up codes |
| Notification Service: identity email and SMS | Consumes the admin security events over RabbitMQ, renders Azure Blob templates, records Azure Table history, sends through Mailtrap email and SMS, retries unsent mail. Local compose uses Mailtrap Local (`mailtrap-local:3535`, sandbox UI on `127.0.0.1:3550`) |
| Gateway control plane | YARP routes and clusters from `gateway_db` with a polling refresh job, JWT validation, tenant and permission route policies, forwarded identity headers, subscription keys, management API, OpenAPI import, `Gateway-Admin` role |
| Gateway SPA | `blogopedia-gateway-spa` OIDC client; dashboard, APIs, import wizard, route and cluster editors, live config, subscriptions with show-once keys |
| Admin SPA shell | OIDC login and logout, Stitch dashboard on mock data, permission-gated menu and placeholder routes (detail below) |
| User web boilerplate | Next.js 16 App Router (`src/webapps/user-web`) replacing `user-spa`: standalone Node 24 container, design-system styling, Redux Toolkit + RTK Query store, OTel + `pino`, Gateway client, blog layout and routes on contract-shaped mock fixtures, SEO metadata, sitemap, Vitest and Playwright tests (feature F00). Header, footer, home, archive, and article pages restyled to the Stitch "Blogopedia Home" and "Blogopedia Article" desktop and mobile screens (`screens/blogopedia-*`, reference `.cursor/skills/blogopedia-frontend/user-web-blog.md`) |
| Media Service and Media Processor Worker | SAS upload and download on Postgres `media_db` with EF Core migrations and Azurite blobs, image derivatives from the worker, Gateway `/media` routes, and the User web `MediaUpload` component (feature F04) |
| Compose | Every host, worker, Admin SPA, Gateway SPA, User web (`user-web`), and platform container (Postgres, MongoDB, Redis, RabbitMQ, Azurite, Elasticsearch, Kibana, Jaeger, Mailtrap Local, admin UIs) on `blogopedia-edge` and `blogopedia-internal` |
| Postman | `docs/postman/identity-server` (discovery, machine token, admin login with PKCE) `docs/postman/gateway` (six management and proxy scenarios), and `docs/postman/media` (upload flow and failure scenarios) |
| Branching | `develop` created from `main`. Feature work uses `feature/<id>-<slug>` branches. Releases tag `vMAJOR.MINOR.PATCH` from root `VERSION`. See [`branching-and-releases.md`](branching-and-releases.md) |

Not started yet:

- Identity, Content, Comment, Engagement, Search, Settings, and Audit services are `Program.cs` scaffolds with empty layer projects
- The other four workers are `Program.cs` scaffolds
- Identity Server user tenant (`user_users_db`, `/user/account/**`) and account-management write APIs
- User web server-side OIDC sign-in, live Gateway data, and Stitch designs for the studio, account, and signed-in screens (scaffold, blog boilerplate, and the home and article designs are done; see [`user-web-implementation-plan.md`](user-web-implementation-plan.md)). Mobile app does not exist yet
- No domain service API is onboarded into Gateway yet

### Admin SPA

Dashboard shell with dummy data. No backend or Gateway calls yet.

Completed:

- [x] OIDC login and logout through Identity Server (`blogopedia-admin-spa`, authorization code with PKCE, refresh tokens). Unauthenticated visits redirect to `/admin/account/login`; the SPA has no login form.
- [x] Account center link to Identity Server `/admin/account/manage`, opened from the topbar account menu
- [x] Dashboard shell in `src/app/layout` (sidebar, topbar) on the shared green design-system tokens
- [x] Shell and dashboard restyled to the Stitch "Dashboard — Desktop/Mobile" screens (`screens/dashboard-*`): profile card sidebar, hairline KPI cards, pending review list, weekly publishing chart, moderation queue, `bp:*` stroke icons, phone drop-down drawer. Reference: `.cursor/skills/blogopedia-frontend/admin-dashboard.md`
- [x] NgRx root state (`auth`, `sidenav`, `mobileView`) and the `dashboard` feature state, with the dashboard fed by a mock service behind `DASHBOARD_SERVICE_TOKEN`
- [x] Permission-gated menu and placeholder routes for the planned screens: review queue, posts, categories and tags, comment moderation, users, staff directory, settings, audit log, notifications
- [x] Unit tests for the claim mapper, permission filtering, and sidebar; `ng build` passes

Deferred:

- Gateway-backed data replacing the mock dashboard service
- The real screens behind each placeholder route
- Checking the role-based menu against live tokens for each admin role (login with 2FA was not exercised in this slice)
- XSS hardening (strict CSP, Trusted Types, sanitized Markdown rendering, short admin access-token and absolute refresh-token lifetimes) and an explicit decision on an Admin-only security BFF before the review queue or manager editor renders user-authored post bodies

## Feature roadmap

From here on, Blogopedia is built one feature at a time. A feature is a vertical slice: it delivers the backend API, events, and workers it needs, the Identity console and Gateway portal configuration, the Admin SPA and User web screens, tests, and Postman collections together, so that a user can exercise it end to end through Gateway.

### Definition of done for every feature

- Backend in the owning service, in the reserved folders, with unit and integration tests
- New `svc-*` or `worker-*` clients and `*.internal` scopes registered in the Identity console, never in seed code
- Service API onboarded into Gateway through the Gateway SPA portal, published, and verified with a proxied call
- Admin SPA and User web screens wired to Gateway, gated by `permission` claims
- Postman environment and one collection per scenario in `docs/postman/<service>/`, run with Newman against the stack
- Compose service settings updated, containers rebuilt, desktop and mobile layouts checked
- Matching tracker updated and this roadmap's status column changed

### Feature list

Order follows dependencies. Features in the same row band can run in parallel once their dependencies are done.

Revised 19 Dec 2026 to add Reader and Author registration with email activation and ADMIN approval, the Identity Server profile page, the anonymous and member experience, and the author dashboard, then again to put the User web Next.js replacement first as F00. Feature numbers changed in these revisions; trackers use the numbers below.

Revised 28 Dec 2026: Media Service stores `MediaAsset` metadata in Postgres `media_db` and file binaries in Azure Blob Storage (Azurite locally). MongoDB GridFS is no longer the media store. Uploads and downloads use one central SAS pattern: Media Service mints every SAS URL, and clients PUT or GET blob bytes directly.

| # | Feature | Owning services and workers | Screens | Depends on | Status |
|---|---|---|---|---|---|
| F00 | User web Next.js app and blog boilerplate | User web | Blog layout, home, post, category, tag, author, search, studio, and sign-in placeholders on mock data | — | Done |
| F01 | Domain-service platform kit | `Blogopedia.Hosting`, `Blogopedia.Contracts` | — | — | Done |
| F02 | Registration and email activation | Identity Server, Notification Service | Identity Server register (Reader or Author), confirm email, activation notices, user account center | — | Done |
| F03 | User web sign-in | User web | Sign-in, sign-out, account menu | F00, F02 | Done |
| F04 | Media upload and processing | Media Service, Media Processor Worker | Shared upload component | F01 | Done |
| F05 | User profiles and profile page | Identity Service, Identity Server, Media Service | Identity Server `/user/profile` | F02, F04 | Pending |
| F06 | Directories and account management | Identity Service, Identity Server, Gateway | Admin SPA users and staff lists and actions | F05 | Pending |
| F07 | Author registration approval | Identity Server, Identity Service, Notification Service | Admin SPA author applications; Identity Server application status and become-an-author request | F02, F06 | Pending |
| F08 | Categories and tags | Content Service | Admin SPA categories and tags | F01 | Pending |
| F09 | Creator workspace (drafts) | Content Service | User web studio drafts and editor | F03, F04, F07, F08 | Pending |
| F10 | Editorial review and publishing | Content Service | Admin SPA review queue, posts, manager editor | F09 | Pending |
| F11 | Public reading and member experience | Content, Identity, and Media services, User web | Home, post, category, tag, and author pages on live data; sign-in prompts; For you feed | F05, F10 | Pending |
| F12 | Comments and moderation | Comment Service | User web thread with anonymous preview; Admin SPA moderation | F11 | Pending |
| F13 | Likes, bookmarks, and views | Engagement Service, Engagement Aggregator Worker | User web buttons and bookmarks page | F11, F12 | Pending |
| F14 | Author dashboard | Content, Engagement, and Comment services, Engagement Aggregator Worker | User web `/studio` dashboard | F10, F12, F13 | Pending |
| F15 | Full-text search | Search Service, Search Indexer Worker | User web search and suggest | F11, F13 | Pending |
| F16 | Site settings and maintenance mode | Settings Service, Gateway | Admin SPA settings; User web public settings | F01 | Pending |
| F17 | In-app notifications | Notification Service, Notification Dispatcher Worker | Inbox and unread badge in Admin SPA and User web | F05, F07, F10, F12 | Pending |
| F18 | Audit trail | Audit Service, Audit Projector Worker | Admin SPA audit log | F06, F07, F10, F16 | Pending |
| F19 | Admin dashboard on live data | Admin SPA | Dashboard KPIs, pending author applications, review list, chart, moderation queue | F07, F10, F12, F13 | Pending |
| F20 | Mobile app | `mobile-app` (React Native) | Reader and author screens | F11–F15, F17 | Pending |
| F21 | CI/CD and production readiness | GitHub Actions, compose, Identity Server | — | runs alongside, finishes last | In progress |

### Feature scope

**F00. User web Next.js app and blog boilerplate** (first; no backend change, no sign-in)

- Phase 1 of the [User web plan](user-web-implementation-plan.md): delete the Angular `src/webapps/user-spa`, scaffold `src/webapps/user-web` (Next.js 16 App Router, React 19, TypeScript strict, React Compiler, Cache Components, Turbopack, `output: 'standalone'`), design-system styles, Redux Toolkit store with RTK Query, Zod config, `server-only` Gateway client, OpenTelemetry and `pino`, Vitest, React Testing Library, MSW, and Playwright
- Blog boilerplate pages on every User web route, rendered on the server from typed mock fixtures shaped like the Content Service `PostCard`, `PostDetail`, `Category`, and `Tag` contracts:
  - Shared layout: header with brand, primary navigation (Home, categories, search), Register link to Identity Server `/user/account/register`, and a Sign in link that starts the F03 OIDC flow; footer; mobile navigation drawer
  - Home feed with a featured post and paged post cards; post detail with byline, cover placeholder, category, tags, body as plain paragraphs, and an empty comments area; category, tag, and author listing pages; search with a `q` filter over the fixtures
  - `/me/bookmarks`, `/notifications`, and `/studio` pages with empty states; `not-found`, `error`, and `loading` pages
- Page loaders live in `features/<feature>/server` behind the same signatures the Gateway calls will use, so F11 swaps the data source without changing pages
- Basic SEO: title template, per-page `generateMetadata` from the fixtures, `robots.ts`, and a `sitemap.ts` over the fixtures
- Boilerplate uses existing `bp-*` classes and `--bp-*` tokens only. It is structure, not the final design: the Stitch screens restyle these pages inside their features, and route paths become a public contract only when those screens are accepted
- Dockerfile (Node 24 standalone), compose `user-web` replacing `user-spa` on ports 4201 and 4301, CI image `blogopedia-user-web` and npm test steps, README
- Done when `npm run lint`, `npm run typecheck`, `npm test`, and `npm run build` pass, the container is healthy, a Playwright smoke test walks home, post, category, and search, and desktop and mobile layouts are checked. No Postman collection, because the feature adds no API

**F01. Domain-service platform kit** (enabler, built once and reused)

- Bearer-token validation for domain APIs in `Blogopedia.Hosting`: issuer, audience `blogopedia-api`, tenant and permission policies with the same `tenant:<tenant>|perm:<permission>` shape Gateway uses, and a current-user accessor for `sub`, `tenant`, roles, and permissions
- Machine-token authorization for `/internal/v1/**` on scope plus `client_id`; user tokens rejected there
- Client-credentials `HttpClient` handler with token caching for service-to-service and worker calls
- Redis cache registration for the services that cache
- Reuse the existing MassTransit helper, envelopes, paging, and OpenAPI examples. Unit tests for the policies and the token handler

**F02. Registration and email activation** (rules in [Registration and activation](#registration-and-activation))

- Identity Server: `user_users_db` with `AccountStatus` and `AccountType`, `USER` and `Content-Creator` roles with the user permission catalog, separate tenant cookie
- `/user/account/register` with an account type choice, Reader or Author. Author applicants also fill a short application (motivation, writing topics, optional portfolio link)
- Email confirmation for every new account: `UserEmailConfirmationRequested` drives a Notification Service email with a 24-hour link to `/user/account/confirm-email`; resend has a 60-second cooldown
- Activation gate: login refuses unconfirmed, pending-approval, rejected, and deactivated accounts with a status-specific message; `IProfileService.IsActiveAsync` applies the same rule to token issue and refresh
- Confirmed Readers become `Active`. Confirmed Author applicants become `PendingApproval` (the approval itself is F07)
- `/user/account/login`, `forgot-password`, `reset-password`, `logout`, and the user account center `/user/account/manage` (overview, change password)
- `blogopedia-user-web` (confidential) and `blogopedia-mobile` (public) clients registered in the Identity console
- `AccountRegistered` (with `accountType`), `AccountEmailConfirmed`, and `AccountLoggedIn` events; Notification Service sends user-tenant confirmation and reset emails
- Tests and Postman: register a Reader, confirm, sign in; unconfirmed and pending logins refused

**F03. User web sign-in**

- Phase 2 of the [User web plan](user-web-implementation-plan.md) on the `blogopedia-user-web` client registered in F02: server-side OIDC session in Redis, `/api/v1` proxy to Gateway, route protection for account and studio pages
- Header sign-in and sign-out, account menu linking to the Identity Server account center. The profile page link lands with F05
- Register, confirm, sign-in, and Account Center keep a signed return ticket so readers land back on User web, including after a tampered return value. User-tenant sessions cannot stay on Identity `/` or staff ops pages
- Optional user-tenant 2FA, matching admin: Email or SMS, phone verification for SMS, 2FA off until the user enables it. Authenticator apps stay deferred
- Postman: User web login in `docs/postman/identity-server/`

**F04. Media upload and processing**

- Media Service on Postgres `media_db` for metadata and Azure Blob Storage for binaries (Azurite locally): SAS upload start and complete, type and size rules, metadata, file, thumbnail, delete, admin list, internal metadata and processing routes
- Central SAS pattern for every caller ([Media SAS pattern](#media-sas-pattern)): start upload, PUT to the write SAS, complete, then read through a short-lived read SAS
- Internal avatar SAS routes for the Identity Server profile page (`media.internal`)
- Ready avatars are public. Covers and attachments are readable only by their owner or a `media:manage` holder until F11 adds published-post access. Anonymous attachment downloads get `401` ([Public and member experience](#public-and-member-experience))
- Media Processor Worker: consumes `MediaUploaded`, builds thumbnail, square avatar, and cover derivatives, marks `Ready` or `Failed`
- `MediaUploaded`, `MediaProcessed`, `MediaProcessingFailed`, `MediaDeleted` events
- Screens: shared upload component that runs the central SAS pattern
- Failure scenarios in [Media failure scenarios and tests](#media-failure-scenarios-and-tests) are implemented and covered by unit, integration, worker, and Postman cases
- Identity console onboarding for `media.internal`, `svc-media`, `worker-media-processor`, and `media.internal` on `svc-identity-server`. Never through seed code, SQL, or appsettings
- Gateway SPA onboarding of Media Service from the OpenAPI JSON `http://media-service:8080/openapi/v1.json`, public prefix `/media`, with callers sending `Api-Version: v1`. Gateway rewrites that to Media Service `/api/v1/media`. Import, review routes and policies, save draft, publish, Live config, and a proxied call. Never through SQL, Gateway appsettings routes, or scripted `/api/v1/gateway/**` writes. Internal `/internal/v1/media/**` routes and SAS blob URLs stay off Gateway

**F05. User profiles and profile page** (rules in [User profiles](#user-profiles))

- Identity Service: `user_profiles_db` profile records kept apart from the Identity Server user tables; a profile row is created on `AccountRegistered`
- Profile fields: display name, headline, bio, photo, location, website, and social links
- Internal profile routes `GET` and `PUT /internal/v1/identity/profiles/user/{userId}` for Identity Server, callable only by `svc-identity-server` (`identity.internal`, `media.internal`), registered in the Identity console
- Identity Server `/user/profile` page, separate from the account center: edit details, upload, replace, or remove the photo through Media Service, live preview of the public author card
- `GET /api/v1/identity/me`, `PUT /api/v1/identity/me` (kept for API clients), public author card and batch with the new fields, Redis cache, `UserProfileUpserted` event
- Account center and profile page link to each other; the User web account menu links to the profile page
- Tests and Postman: profile read and update, photo upload, field validation

**F06. Directories and account management**

- Identity Service read-only adapters over both tenant user stores: admin user list and detail (with `accountStatus` and `accountType`), staff list and detail, permission and role catalogs, `admin_profiles_db` for staff `/me`
- Identity Server write APIs: create staff, set roles, activate or deactivate, ADMIN-initiated password reset
- Gateway route `/api/v1/identity/admin/accounts/**` to Identity Server, onboarded in the portal
- `AccountRolesChanged`, `AccountActivated`, `AccountDeactivated` events; Identity Service consumes them and publishes `UserDeactivated`
- Internal author and recipient APIs (`identity.internal`)
- Screens: Admin SPA users list and staff directory, create staff, grant or revoke `Content-Creator`, assign staff roles (including `Identity-Admin` and `Gateway-Admin`), activate or deactivate, reset password

**F07. Author registration approval**

- Identity Server: `AuthorApplication` records in `user_users_db`; approve (adds `Content-Creator`, sets `Active`) and reject with a reason; new admin permission `author-application:review`, held by `ADMIN` only
- Identity Service: `GET /api/v1/identity/admin/author-applications` list and detail, read-only over the user store
- Become an author: an `Active` Reader applies from `/user/account/manage/author` and stays a Reader while the application is pending
- `AuthorApplicationSubmitted`, `AuthorApplicationApproved`, `AuthorApplicationRejected` events
- Notification Service: email ADMINs when an application arrives (recipients from the Identity Service recipients API) and email the applicant on the decision
- Screens: Admin SPA author applications queue with pending count, detail with approve and reject; Identity Server pending and rejected notices on login and in the account center

**F08. Categories and tags**

- Content Service foundation: `content_db`, Category and Tag entities, public `GET` routes, admin create, update, and activate routes
- `CategoryChanged` and `TagChanged` events
- Screen: Admin SPA categories and tags

**F09. Creator workspace (drafts)**

- Content Service: Post entity and `me/posts` routes (create, list, get, update, attach cover and attachments, delete draft)
- `PostCreated` and `PostUpdated` events
- Screens: User web studio with draft list, Markdown editor, cover upload, status badges; requires `post:create`, so only approved Authors see it

**F10. Editorial review and publishing**

- Content Service: submit and resubmit, review queue, open review, approve or reject with reason, unpublish, republish, manager edit, feature flag, full editorial state machine
- Internal publication route (`content.internal`) for Comment, Engagement, and Media
- `PostSubmitted`, `PostPublished`, `PostRejected`, `PostUnpublished`, `PostDeleted` events
- Admin SPA hardening first: strict CSP, Trusted Types, sanitized Markdown, short admin token lifetimes, and the Admin security BFF decision
- Screens: Admin SPA review queue, all-posts list, manager editor and preview; User web submit action and rejection reason

**F11. Public reading and member experience** (rules in [Public and member experience](#public-and-member-experience))

- Content Service: published list and post by slug with Redis cache, multi-category filter for the For you feed; Media Service public access for published-post covers, signed-in access to attachments on published posts, and the owner delete guard for media on published posts
- Identity Server profile page gains `preferredCategoryIds` (needs F08 categories)
- User web: the F00 boilerplate pages switch from mock data to Gateway data: home feed with featured posts, post detail with rendered Markdown and cover, category and tag listings, public author page from the profile, anonymous browsing
- Signed-in extras: For you feed from preferred categories, attachment downloads; gated actions show a sign-in prompt that returns to the same page
- Tests: anonymous and signed-in rendering, attachment gate, server HTML carries metadata

**F12. Comments and moderation**

- Comment Service on MongoDB `comment_db`: thread for published posts, create, edit own, delete own, one reply level, moderation list, hide, restore, publication check over client credentials
- Anonymous preview: anonymous thread requests return only the first `anonymousCommentPreviewCount` top-level comments (default 3) with `totalCount` and `isTruncated`
- Comments store `postAuthorId` from the publication check; `GET /api/v1/comments/me/received` lists comments on the caller's posts for the author dashboard
- `CommentCreated`, `CommentUpdated`, `CommentHidden`, `CommentDeleted` events
- Screens: User web comment thread with anonymous preview and sign-in prompt; Admin SPA comment moderation

**F13. Likes, bookmarks, and views**

- Engagement Service: `engagement_db`, idempotent like and bookmark, anonymous view registration, summary and batch summaries, own bookmarks, admin raw counts, Redis hot counters
- Engagement Service keeps a post-to-author map from `PostPublished`
- Engagement Aggregator Worker: flushes counters into totals and `post_daily_stats`, keeps `commentCount` from comment events, publishes `EngagementCountsFlushed`
- Screens: User web like and bookmark buttons, counts on cards, bookmarks page

**F14. Author dashboard** (rules in [Author dashboard](#author-dashboard))

- Content Service: `GET /api/v1/content/me/posts/summary` (counts by status) and `GET /api/v1/content/me/posts/activity` (review timeline from post status history)
- Engagement Service: `GET /api/v1/engagement/me/author-stats` (totals, period change, daily series) and `.../top-posts`
- Comment Service: recent comments on my posts (from F12)
- Screen: User web `/studio` dashboard with posts by status, needs attention, totals, trend chart, top posts, recent comments, review timeline. Requires `post:read-own`; Readers see a become-an-author prompt instead

**F15. Full-text search**

- Search Indexer Worker: consumes post, media, profile, and engagement events, hydrates author names over `identity.internal`, maintains `blogopedia-posts`
- Search Service: search with filters, sorts, and highlights; title suggestions
- Screens: User web search page and header suggest box

**F16. Site settings and maintenance mode**

- Settings Service: `settings_db`, public and admin settings, Redis cache, `SettingsChanged` event
- Gateway: maintenance mode returns 503 for non-admin writes
- Consumers honour `commentsEnabled`, `likesEnabled`, `allowCreatorSubmissions`, `anonymousCommentPreviewCount`, and `defaultPageSize`
- Screens: Admin SPA settings and featured posts; User web site name, tagline, and toggles from public settings

**F17. In-app notifications**

- Notification Service inbox on MongoDB `notification_db`: list, unread count, mark read, mark all read
- Notification Dispatcher Worker: recipient rules for author application, submitted, published, rejected, unpublished, comment, and reply events, using the Identity Service recipients API
- Screens: notification bell, unread badge, and inbox page in Admin SPA and User web

**F18. Audit trail**

- Audit Projector Worker: consumes every write-side event, including registration, author application, and `IdentityConfigurationChanged` events, and appends to `audit_db`
- Audit Service: filtered, paged record query
- Screen: Admin SPA audit log with actor, action, entity, and date filters

**F19. Admin dashboard on live data**

- Replace the mock `DASHBOARD_SERVICE_TOKEN` implementation with Gateway calls: KPIs, pending author applications, pending review list, weekly publishing chart, moderation queue
- Check the role-based menu against live tokens for `ADMIN` and `Content-Manager`, with 2FA

**F20. Mobile app**

- React Native client on the user tenant with system-browser PKCE (`blogopedia-mobile`)
- Feed, post detail, search, comments, likes, bookmarks, notifications, author dashboard, and creator drafts with cover picker and submit
- Registration, account center, and profile editing open the Identity Server pages in the system browser

**F21. CI/CD and production readiness**

- GitHub Actions: build and test, code analysis, container validation, GitHub releases, and manual Docker Hub publish for all images or only the services that changed, including `gateway-spa`
- Branching: `develop` from `main`, `feature/<id>-<slug>` branches, semver tags `vMAJOR.MINOR.PATCH` from root `VERSION`. See [`branching-and-releases.md`](branching-and-releases.md)
- Production signing certificate and Duende license key, production Azure Table and Blob storage, secrets outside source control
- Security review of token lifetimes, CSP, and rate limits; load check of public read paths
- Compose E2E and User web Playwright in CI after the default pipeline is green

## Product boundaries

- **Admin SPA** (Angular 22, module-based): roles `ADMIN`, `Content-Manager`
- **User web** (Next.js App Router with SSR, Redux Toolkit): roles `USER` (Reader), `Content-Creator`. Replaces the earlier Angular User SPA scaffold so public pages are indexable
- **Gateway SPA** (Angular 22, module-based): role `Gateway-Admin`; onboards APIs into the Gateway and issues subscription keys
- **Mobile app** (React Native): same User web capabilities (read, comment, like, create/submit posts)
- **Registration rule**: people register on the Identity Server user register page as a Reader or an Author. Every account confirms its email before it can sign in. Author accounts also need ADMIN approval. See [Registration and activation](#registration-and-activation)
- **Publishing rule**: Authors (Content Creators) submit drafts. Content Managers review and publish.
- **Features**: published post list/read, categories, tags, author profiles, full-text search, comments with moderation, likes/bookmarks/view counts, cover images and attachments, notifications, Identity Server profile page, public reading with member extras ([Public and member experience](#public-and-member-experience)), author dashboard ([Author dashboard](#author-dashboard))
- **Identity**: Duende IdentityServer. One IdentityServer process hosts two tenants: `user` and `admin`. App roles and permission maps live in those tenant stores. Runtime API authorization uses **permissions**. Roles remain the assignment groups that grant those permissions.

### Tenants and roles

**User tenant** (`tenant = user`) — User web and Mobile

- Role `USER` → Reader
- Role `Content-Creator` → Content Creator, shown in the product as **Author**; also has Reader capabilities. The role name and token claim stay `Content-Creator`
- Accounts are public Blogopedia users
- Self-registration offers two account types. **Reader** creates a `USER` that becomes active after email confirmation. **Author** creates a `USER` with an author application; after email confirmation and ADMIN approval the account becomes active and gains `Content-Creator`
- ADMIN can still grant or revoke `Content-Creator` directly, and an active Reader can apply to become an Author

**Admin tenant** (`tenant = admin`) — Admin SPA and Gateway SPA

- Role `Content-Manager` → Content Manager
- Role `ADMIN` → Admin; ADMIN can perform Content Manager actions and site administration
- Role `Identity-Admin` → Identity platform administrator; manages Identity Server clients, API resources, API scopes, identity resources, and client secrets through the Identity Server console. `ADMIN` does not include `Identity-Admin`, and `Identity-Admin` does not include `ADMIN` (separation of duties). One staff account may hold both roles
- Role `Gateway-Admin` → Gateway platform administrator; onboards APIs, edits YARP routes and clusters, publishes or disables APIs, and manages subscriptions and keys through the Gateway SPA. Like `Identity-Admin`, it is separate from `ADMIN`, and one staff account may hold several of these roles
- Staff accounts are created by ADMIN. Admin SPA has no public self-registration

A person may hold more than one role **inside one tenant**. The effective role set is the union of that account’s roles. The effective permission set is the union of the permissions mapped to those roles. A user-tenant account cannot sign in to Admin SPA. An admin-tenant account cannot sign in to User web or Mobile. The same email may exist in both tenants as two separate accounts with separate ids.

### Roles and permissions

Roles answer **who the account is**. Permissions answer **what the token may do**.

Identity Server stores, per tenant:

- the permission catalog
- the role catalog
- role-permission maps
- user-role assignments

Identity Server computes effective permissions at token issue and refresh from the current role-permission maps. Domain APIs, Gateway permission gates, Admin SPA, Gateway SPA, and User web authorize on **permission claims**. Role claims stay on the token for UI labels, directory filters, and coarse product language. Ownership, tenant, publication state, and resource rules still live in the owning domain service.

v1 does not assign permissions directly to a user. ADMIN assigns roles. Permission changes for a role take effect on the next access-token refresh. Per-user extra permissions and custom roles are deferred.

### Role capabilities

- **Anonymous visitor** (no account): browse and read published posts, search, see counts, and preview comments. See [Public and member experience](#public-and-member-experience)
- **Reader**: browse/search published posts, read full comment threads, comment, like, bookmark, download attachments, For you feed, edit own profile, notifications, apply to become an Author
- **Content Creator (Author)**: Reader capabilities plus create/edit own drafts, upload media for own posts, submit for review, see own unpublished posts, receive review outcomes, public author page, personal [author dashboard](#author-dashboard)
- **Content Manager**: review queue, approve/publish/reject/unpublish any post, moderate comments, manage categories/tags, view engagement summaries, **view the normal (user-tenant) user list**
- **ADMIN**: Content Manager capabilities plus site settings, maintenance flags, featured posts, staff directory, role assignment, account activate/deactivate, **approve or reject Author registrations**, audit access
- **Identity-Admin**: Identity Server console only — read the OIDC configuration, manage API scopes, API resources, and identity resources, register clients with grant types, scopes, and redirect URIs, and generate or revoke client secrets. No content, settings, or staff capabilities
- **Gateway-Admin**: Gateway SPA only — read stored and live Gateway config, import APIs from OpenAPI documents, edit routes and clusters, publish or disable APIs, create subscriptions, assign APIs, and issue, regenerate, suspend, or revoke subscription keys. No content, settings, staff, or Identity console capabilities

### Permission catalog

Permission names use `resource:action`. Each tenant has its own catalog. A permission from the user catalog never authorizes an admin-tenant route, and the reverse is also true.

**User tenant permissions**

- `post:read-published` — read published posts, categories, tags, search
- `post:read-own` — read own posts in any status, own post summary and activity, and own author dashboard statistics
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
- `profile:update-own` — update own profile details and photo (the Identity Server profile page checks the signed-in session; API clients use `PUT /me`)
- `notification:read-own` — read and mark own inbox

Signed-in access to attachment files needs only a valid user-tenant or admin-tenant token; no extra permission.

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
- `author-application:review` — list, approve, and reject Author registrations and become-an-author requests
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

`USER`

- `post:read-published`, `comment:read`, `comment:write`, `comment:update-own`, `comment:delete-own`
- `like:write`, `bookmark:write`
- `profile:read-own`, `profile:update-own`, `notification:read-own`
- `media:upload-own` for `Avatar` only

`Content-Creator`

- every `USER` permission
- `post:read-own`, `post:create`, `post:update-own`, `post:delete-own-draft`, `post:submit`
- `media:upload-own` for cover and attachments

`Content-Manager`

- `post:read-any`, `post:update-any`, `post:review`, `post:publish`, `post:unpublish`, `post:feature`
- `category:manage`, `tag:manage`
- `comment:moderate`, `media:manage`, `engagement:read-admin`
- `user:list`, `user:read`
- `profile:read-own`, `profile:update-own`, `notification:read-own`

`ADMIN`

- every `Content-Manager` permission
- `staff:list`, `staff:manage`
- `account:assign-roles`, `account:activate`, `account:reset-password`
- `author-application:review` (ADMIN only; `Content-Manager` does not receive it)
- `settings:read`, `settings:update`
- `audit:read`

`Identity-Admin`

- `identity-config:read`, `identity-resource:manage`, `identity-client:manage`, `identity-secret:manage`
- `profile:read-own`, `profile:update-own`, `notification:read-own`

`Gateway-Admin`

- `gateway-config:read`, `gateway-api:manage`, `gateway-subscription:manage`
- `profile:read-own`, `profile:update-own`, `notification:read-own`

Anonymous browse still works without a token for published content, search, public settings, covers and avatars, and the anonymous comment preview. Attachment files need a signed-in token. Authenticated writes require the matching tenant token **and** the permission for that action.

## Target topology

```mermaid
flowchart TB
  subgraph clients [Clients]
    AdminSpa[AdminSpa]
    UserSpa[UserWebNextJs]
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
  UserSpa -->|"OIDC user login, server-side session"| IdentityServer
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

YARP is the only public HTTP entry for **Blogopedia business APIs**. IdentityServer is a separate public OIDC host with its own issuer URL. Browser and mobile clients never call domain services directly. Media blob bytes are the one storage exception: after Media Service issues a SAS URL, the client PUTs or GETs that blob on Azurite or Azure Blob Storage. Start, complete, metadata, delete, and SAS minting still go through Gateway. Service-to-service and worker-to-service HTTP calls use IdentityServer client-credentials tokens on the internal network. Observability (OTEL traces to Jaeger, logs to Elasticsearch) is platform infrastructure, not a product service.

## Observability

Logs and traces are shared platform concerns. Each HTTP host and worker owns only its process settings. Shared setup lives in `Blogopedia.Observability` and is started by `AddBlogopediaHost` or `AddBlogopediaWorkerHost`.

- Application logs: Serilog console locally, optional Elasticsearch sink per process. Each host keeps its own `Observability:Elasticsearch:IndexPattern`. Logs whose request path is `/health` stay out of Elasticsearch so compose probes do not fill the log store.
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

**1. Identity Server (**`identity-server`**)** — Duende IdentityServer on .NET 10

- Single IdentityServer for the whole solution
- Two tenants in one process: `user` and `admin`
- Two ASP.NET Identity stacks, one per tenant, following the dual-store pattern used by the Blogsphere IdentityService host
- Two hosted login experiences:
  - User login page: `/user/account/login` (also register as Reader or Author, confirm email, forgot password, optional 2FA, logout). Login is refused until the account is active ([Registration and activation](#registration-and-activation))
  - User Account Center: `/user/account/manage/**` for a signed-in user to see account status, change password, verify a phone number, manage optional 2FA, and apply to become an Author
  - User profile page: `/user/profile`, separate from the Account Center, to edit profile details and photo. Identity Server renders the page; Identity Service owns the data ([User profiles](#user-profiles))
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
  - `user_users_db` — user-tenant accounts, passwords, account status and type, author applications, roles, permissions, role maps, claims
  - `admin_users_db` — admin-tenant accounts, passwords, roles, permissions, role maps, claims
  - Data-protection keys persist with Identity Server so login cookies survive restarts
- Does **not** own Blogopedia profile fields (bio, avatar, preferred categories). It hosts the profile page UI and reads and writes those fields through Identity Service internal routes with the `svc-identity-server` machine client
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

**2. YARP Gateway (**`gateway`**)**

- Single HTTP(S) front door for Admin SPA, User web, Mobile, and Gateway SPA **API** traffic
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

**3. Admin SPA (**`admin-spa`**)**

- Angular 22 NgModule app
- Unauthenticated visit redirects to IdentityServer Admin login page
- Screens: dashboard, review queue, post editor (manager), category/tag admin, comment moderation, **normal user list**, **author applications** (ADMIN, `author-application:review`), staff directory (ADMIN), settings, audit log, notifications
- Talks to IdentityServer for OIDC and to Gateway for APIs
- Hides or disables actions from `permission` claims; role names remain labels

**3a. Gateway SPA (**`gateway-spa`**)**

- Angular 22 NgModule app on the shared green design system
- Admin tenant, `Gateway-Admin` role; unauthenticated visits redirect to the Admin login page
- Screens: dashboard (stored vs live config), onboarded APIs, OpenAPI import wizard, route editor, cluster editor, live config, subscriptions with show-once keys
- Talks to IdentityServer for OIDC and to Gateway `/api/v1/gateway/**` only
- Hides or disables actions from `gateway-*` permission claims

**4. User web (**`user-web`**)**

- Next.js App Router app with server rendering for SEO, Redux Toolkit and RTK Query for client state. Decisions and phases: [`user-web-implementation-plan.md`](user-web-implementation-plan.md)
- Public pages (feed, post, category, tag, author) render on the server with metadata, Open Graph, JSON-LD, and a sitemap
- The Next.js server is the confidential OIDC client `blogopedia-user-web`. Tokens stay in a server-side session (Redis); the browser holds only an `HttpOnly` session cookie
- Unauthenticated protected actions redirect to IdentityServer User login page
- Screens: home/feed and For you feed, post detail, search, author profile, comments, likes/bookmarks, notifications, author studio with the [author dashboard](#author-dashboard), drafts, editor, and submit. Register, account center, and profile editing link to the Identity Server pages
- Anonymous visitors get the limited experience in [Public and member experience](#public-and-member-experience)
- Browser code calls the User web server only. The server calls IdentityServer for OIDC and Gateway for APIs, never a domain service directly
- Shares the green design system through `bp-*` classes and `--bp-*` tokens; no Angular Material, no Tailwind
- Hides creator workspace unless the token has `post:create`

**5. Mobile app (**`mobile-app`**)**

- React Native client for Readers and Content Creators
- Uses the **user tenant** and the User login page (system browser / custom tab)
- Same User Gateway contracts as User web
- Cover image picker uses the central Media SAS pattern

### Domain APIs (.NET 10)

**6. Identity Service (**`identity-service`**)**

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

**7. Content Service (**`content-service`**)**

- Owns posts, editorial state machine, categories, tags, featured flags
- Enforces permission, ownership, and review workflow
- Publishes domain events for search, notifications, audit, engagement cleanup
- Store: **Postgres** `content_db`
- Cache: **Redis** for published post lists and post-by-slug

**8. Media Service (**`media-service`**)**

- Accepts cover images and attachments through the central SAS pattern
- Validates declared type and size at start, sniffs the stored blob at complete, emits `MediaUploaded`
- Serves media metadata; file and thumbnail reads redirect to a short-lived read SAS
- Store: **Postgres** `media_db` for `MediaAsset` metadata; **Azure Blob Storage** for originals and derivatives (Azurite locally). Blobs stay private. Media Service is the only process that opens `media_db`, the media blob container, or the storage account key, and the only process that mints media SAS URLs
- Access: owner for drafts; public for published post media
- When it must confirm a post is published, it calls Content Service with a client-credentials token

**9. Comment Service (**`comment-service`**)**

- Threaded comments on **published** posts
- Reader/Creator create, edit own, soft-delete own when the token has the matching comment permission
- Content Manager/ADMIN hide, restore, delete any when the token has `comment:moderate`
- Store: **MongoDB** `comment_db`
- Confirms published status through Content Service using client credentials
- Events: comment created/hidden for notifications and search snippet freshness if needed

**10. Engagement Service (**`engagement-service`**)**

- Likes, bookmarks, view counts
- Idempotent like/unlike and bookmark/unbookmark
- View registration is fire-and-forget; durable counts live here
- Store: **Postgres** `engagement_db` for likes/bookmarks; **Redis** for hot counters; aggregator worker flushes counts
- Like/bookmark writes require a user-tenant token with `like:write` or `bookmark:write`
- Confirms published status through Content Service using client credentials

**11. Search Service (**`search-service`**)**

- Query API for published posts: free text, category, tag, author, sort
- Read model only; writes happen in Search Indexer Worker
- Store: **Elasticsearch** content index `blogopedia-posts` (separate from log indices)

**12. Notification Service (**`notification-service`**)**

- Central email owner: consumes identity email events, renders HTML templates, sends mail, and retries unsent history
- In-app notification inbox and mark read / mark all read remain the later inbox slice
- Recipients and inbox templates for editorial and comment events are produced later by Notification Dispatcher Worker
- Email store: **Azurite / Azure Table Storage** `NotificationHistory` and **Azurite / Azure Blob Storage** `notification-templates`
- Inbox store, when that slice lands: **MongoDB** `notification_db`
- User inbox requires a matching tenant token and `notification:read-own`
- Browser clients still call Gateway only. Email send itself is event-driven and does not need an inbox HTTP call

**13. Settings Service (**`settings-service`**)**

- Site name, tagline, comments enabled, likes enabled, maintenance mode, default page size, featured post ids
- Public read of non-sensitive settings; ADMIN write requires `settings:update`
- Store: **Postgres** `settings_db`
- Cache: **Redis**

**14. Audit Service (**`audit-service`**)**

- ADMIN query of editorial and admin actions, gated by `audit:read`
- Written by Audit Projector Worker from domain events
- Store: **Postgres** `audit_db`

### Background processors (.NET console)

**15. Search Indexer Worker (**`search-indexer-worker`**)**

- Consumes content and media events
- Upserts/deletes Search documents when a post is published, updated while published, unpublished, or cover changes
- Hydrates author name through Identity Service internal API with client credentials

**16. Notification Dispatcher Worker (**`notification-dispatcher-worker`**)**

- Consumes editorial, comment, and settings events
- Creates notification documents for the correct recipients through Notification Service internals
- Resolves Content Manager and ADMIN recipients through Identity Service internal API with client credentials
- Does not own Azurite history, blob templates, or SMTP delivery. Those stay on Notification Service.

**17. Media Processor Worker (**`media-processor-worker`**)**

- Consumes `MediaUploaded`
- Reads the stored original through Media Service, produces thumbnail, square avatar, and cover derivatives, marks media `Ready` or `Failed`
- Emits `MediaProcessed` or `MediaProcessingFailed`
- Talks to Media Service internal API with client credentials when it must read or update asset state over HTTP. It does not open `media_db` or the media blob container

**18. Engagement Aggregator Worker (**`engagement-aggregator-worker`**)**

- Flushes Redis view/like counters into Postgres on an interval
- Recalculates post engagement summaries used by Content list cards

**19. Audit Projector Worker (**`audit-projector-worker`**)**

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
- `blogopedia-user-spa` — tenant `user`, seeded for the earlier Angular User SPA. Unused once User web lands; removal is deferred because seeded clients cannot be deleted from the console
- `blogopedia-mobile` — tenant `user`, redirect to Mobile, User login page
- `blogopedia-gateway-spa` — tenant `admin`, redirect to Gateway SPA, Admin login page. Registered in the Identity console, not seed data

Interactive confidential client (Authorization Code + PKCE with a client secret held by a server):

- `blogopedia-user-web` — tenant `user`, the User web Next.js server, User login page. Registered in the Identity console, not seed data. The secret lives in the server environment, never in the browser or the repo

Confidential clients (Client Credentials). Each has its own `client_id` and secret, stored outside source control:

- `svc-gateway` is **not** a token consumer for user calls; Gateway validates tokens and does not swap them
- `svc-identity-server` — Identity Server calling Identity Service profile internals and the Media Service avatar upload (`identity.internal`, `media.internal`) for the profile page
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
- `client_id` — `blogopedia-admin-spa`, `blogopedia-user-web`, `blogopedia-user-spa` (legacy), `blogopedia-mobile`, or `blogopedia-gateway-spa`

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
- `blogopedia-user-web`, `blogopedia-user-spa`, or `blogopedia-mobile` (tenant `user`) → user store, `/user/account/login`

If an already signed-in user-tenant cookie hits an Admin authorize request, IdentityServer does not reuse that session. It sends the browser to the Admin login page. The reverse is also true. Each tenant has its own authentication cookie name so the two login sessions can coexist in one browser.

Store selection never uses email domain. The same email may exist in both stores as two accounts.

### Identity Server user-store model

Each tenant store is an ASP.NET Identity database:

- `User` with account fields, `IsActive`, `LastLoginAt`, lockout, confirmation flags. The user-tenant `User` also has `AccountStatus` (`PendingEmailConfirmation`, `PendingApproval`, `Active`, `Rejected`, `Deactivated`) and `AccountType` (`Reader`, `Author`). It holds no profile fields
- `AuthorApplication` (user tenant only): `applicationId`, `userId`, `source` (`Registration` or `Upgrade`), `motivation`, `topics[]`, `portfolioUrl`, `status` (`Pending`, `Approved`, `Rejected`), `submittedAt`, `decidedAt`, `decidedBy`, `rejectionReason`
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
6. `IsActiveAsync` is false when the user is missing, inactive, or locked out, and for user-tenant accounts whose `AccountStatus` is not `Active`. This blocks token issue and refresh, not just the login page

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
  Spa->>Ids: /connect/authorize client_id=blogopedia-user-web or blogopedia-mobile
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

- User web / Mobile: register on the User login host as a Reader or an Author → `USER` in `user_users_db` with status `PendingEmailConfirmation`. Activation follows [Registration and activation](#registration-and-activation)
- ADMIN approves or rejects Author applications; approval grants `Content-Creator`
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

### Registration and activation

User-tenant registration happens only on the Identity Server page `/user/account/register`. The page asks for an account type.

| Account type | Role at creation | Becomes `Active` when | Extra fields |
|---|---|---|---|
| Reader | `USER` | The email address is confirmed | — |
| Author | `USER` | The email address is confirmed **and** an ADMIN approves the application. Approval adds `Content-Creator` | Motivation (50–1000 characters), up to 5 writing topics, optional `https` portfolio link |

```mermaid
stateDiagram-v2
  [*] --> PendingEmailConfirmation: Register
  PendingEmailConfirmation --> Active: ConfirmEmail_Reader
  PendingEmailConfirmation --> PendingApproval: ConfirmEmail_Author
  PendingApproval --> Active: AdminApprove
  PendingApproval --> Rejected: AdminReject
  Active --> Deactivated: AdminDeactivate
  Deactivated --> Active: AdminActivate
  Rejected --> Active: AdminActivateAsReader
```

Rules:

- Only `Active` accounts can sign in or receive and refresh tokens. The login page checks the password first, then shows a status message: confirm your email (with a resend link), application awaiting review, application not approved, or account deactivated. A wrong password never reveals the status
- Email confirmation uses the ASP.NET Identity email-confirmation token with a 24-hour lifetime. Identity Server publishes `UserEmailConfirmationRequested`; Notification Service sends the email. Resend has a 60-second server-enforced cooldown
- Author applications are stored as `AuthorApplication` rows in `user_users_db`, separate from profile data. They are listed by Identity Service and decided through Identity Server account-management APIs
- Only `ADMIN` (`author-application:review`) approves or rejects. `Content-Manager` cannot
- Approve: add `Content-Creator`, set `Active`, publish `AuthorApplicationApproved`, email the applicant
- Reject: a reason is required and shown to the applicant. Status becomes `Rejected`, `AuthorApplicationRejected` is published, the applicant is emailed, and the account cannot sign in. ADMIN may later activate it as a Reader from the user directory
- Become an author: an `Active` Reader applies from `/user/account/manage/author` with the same fields (`source = Upgrade`). The account stays an active Reader while pending. Approval adds `Content-Creator`; rejection leaves the Reader account unchanged
- Registration publishes `AccountRegistered` with `accountType`. Identity Service creates the profile row from it
- Admin-tenant staff are not affected. They are still created by ADMIN and need no approval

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

## Public and member experience

Published posts stay fully readable without an account, so search engines index the whole article and shared links work. Signing in unlocks participation and personalization, not the article itself. There is no metered paywall in v1.

| Capability | Anonymous visitor | Signed-in Reader | Author |
|---|---|---|---|
| Home feed (latest and featured), category, tag, and author pages | Yes | Yes | Yes |
| For you feed from preferred categories | — | Yes | Yes |
| Read a full published post with cover | Yes | Yes | Yes |
| Search with filters and sorts | Yes | Yes | Yes |
| Like and view counts | See counts | Like, see liked-by-me | Same |
| Comments | First 3 top-level comments, read-only, with the total count | Full thread, comment, reply, edit and delete own | Same |
| Bookmarks | — | Save and list | Same |
| Attachment downloads | Listed; download asks to sign in | Download | Download |
| Notifications | — | Inbox | Inbox with editorial outcomes |
| Profile | — | Edit own on `/user/profile` | Edit own; public author page |
| Studio and author dashboard | — | Become-an-author prompt | Yes |

Rules:

- A gated action (like, bookmark, comment, download, See all comments) shows a sign-in prompt and returns to the same place after login (`/auth/login?returnUrl=` in User web)
- Limits are enforced by the owning service, not only hidden in the UI. Comment Service truncates anonymous threads. Media Service requires a user-tenant or admin-tenant token for attachment files
- The preview size is the public setting `anonymousCommentPreviewCount` (default 3; 0 hides comments from anonymous visitors)
- Anonymous pages render from cache. Signed-in parts (liked by me, bookmark state, For you, unread count) stream after the cached shell
- Readers' display name and photo appear on their comments. Only Authors get a public profile page

## Author dashboard

User web `/studio` opens on the author's personal dashboard. It needs a user-tenant token with `post:read-own`, which only `Content-Creator` holds. A Reader who opens `/studio` sees a become-an-author prompt that links to `/user/account/manage/author`; Gateway and the services still reject a Reader's calls to the author endpoints.

| Widget | Shows | Source |
|---|---|---|
| Posts by status | Counts of `Draft`, `Submitted`, `InReview`, `Published`, `Rejected`, `Unpublished` | `GET /api/v1/content/me/posts/summary` |
| Needs attention | Rejected posts with the reviewer's reason, drafts untouched for 14 days | `GET /api/v1/content/me/posts?status=…` |
| Totals | Views, likes, comments, and bookmarks across my published posts, with change against the previous period | `GET /api/v1/engagement/me/author-stats` |
| Trend | Daily views and likes for 7, 30, or 90 days | `GET /api/v1/engagement/me/author-stats` (`series`) |
| Top posts | Top 5 posts by views or likes in the period | `GET /api/v1/engagement/me/author-stats/top-posts` |
| Recent comments | Latest 10 comments on my posts, with links | `GET /api/v1/comments/me/received` |
| Review timeline | Latest submit, review, publish, reject, and unpublish events on my posts | `GET /api/v1/content/me/posts/activity` |

Data rules:

- Every author endpoint filters by `authorId = sub` from the token. No author can read another author's statistics
- Engagement Service learns each post's author from `PostPublished` and keeps a post-to-author map. Engagement Aggregator Worker writes `post_daily_stats (postId, date, views, likes, comments, bookmarks)` on each flush
- Comment Service stores `postAuthorId` on each comment from the Content publication check
- Content Service records a `PostStatusChange` row on every editorial transition for the review timeline
- Statistics are eventually consistent with the aggregator interval. The dashboard shows when the numbers were last updated

## End-to-end workflows

### A. Browse and read (Reader)

1. Client loads public settings from Settings Service
2. Client requests published posts from Content Service (cached)
3. List cards include author summary from Identity Service (by author ids) and engagement summary from Engagement Service
4. Opening a post: Content Service returns body; Media Service returns cover URL; Comment Service returns thread; Engagement Service records a view event
5. Search bar calls Search Service; results are self-contained cards

Anonymous browse does not require a token. Like, comment, and bookmark require User login and the matching permission.

### B. Create and submit (Content Creator)

1. Creator (an approved, active Author) signs in on the User login page
2. Creator creates a draft in Content Service (`Draft`) when the token has `post:create`
3. Creator uploads cover with the central Media SAS pattern; Media Processor marks it `Ready`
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

Mobile uses the User login page, user-tenant tokens, and the same User Gateway routes as User web. No mobile-specific domain service.

### G. Register and activate (Reader and Author)

1. Visitor opens `/user/account/register` from User web, Mobile, or the login page and picks Reader or Author. Authors also fill the application
2. Identity Server creates the `USER` account with status `PendingEmailConfirmation`, stores the `AuthorApplication` for Authors, and publishes `AccountRegistered` and `UserEmailConfirmationRequested`
3. Identity Service creates the profile row; Notification Service emails the confirmation link
4. Visitor opens the link. A Reader becomes `Active` and can sign in. An Author becomes `PendingApproval`, `AuthorApplicationSubmitted` is published, and Notification Service emails the ADMINs
5. ADMIN opens the author applications queue in Admin SPA and approves or rejects with a reason through Gateway → Identity Server
6. Approval adds `Content-Creator` and sets `Active`; rejection sets `Rejected`. Either way the applicant is emailed and Audit Projector records the decision
7. The new account completes its details on `/user/profile`

```mermaid
sequenceDiagram
  participant Visitor
  participant Ids as IdentityServer
  participant Profile as IdentityService
  participant Notify as NotificationService
  participant AdminSpa
  participant Gateway

  Visitor->>Ids: POST /user/account/register type=Author
  Ids-->>Notify: UserEmailConfirmationRequested
  Ids-->>Profile: AccountRegistered
  Notify-->>Visitor: Confirmation email
  Visitor->>Ids: GET /user/account/confirm-email
  Ids-->>Notify: AuthorApplicationSubmitted
  Notify-->>AdminSpa: Email to ADMINs
  AdminSpa->>Gateway: GET identity/admin/author-applications
  Gateway->>Profile: Read pending applications
  AdminSpa->>Gateway: POST identity/admin/accounts/user/userId/author-application/decision
  Gateway->>Ids: Approve or reject
  Ids-->>Notify: AuthorApplicationApproved
  Notify-->>Visitor: Approval email
```

## Gateway routing contract

Domain services listen on `/api/v1/<service>`. Gateway management stays under `/api/v1/gateway`. Public Media calls use Gateway `/media/**` and the `Api-Version` header; Gateway rewrites that path to Media Service `/api/v1/media/**`. Other domain APIs keep the `/api/v1/<service>` public prefix until they are onboarded with the same versionless pattern. IdentityServer OIDC and login pages are **not** under `/api/v1` and are **not** proxied as Blogopedia APIs, except the ADMIN account-management writes listed below.

- `/api/v1/identity/**` → Identity Service, except `/api/v1/identity/admin/accounts/**`
- `/api/v1/identity/admin/accounts/**` → Identity Server account-management writes
- `/api/v1/content/**` → Content Service
- Gateway `/media/**` with `Api-Version: v1` → Media Service `/api/v1/media/**`
- `/api/v1/comments/**` → Comment Service
- `/api/v1/engagement/**` → Engagement Service
- `/api/v1/search/**` → Search Service
- `/api/v1/notifications/**` → Notification Service
- `/api/v1/settings/**` → Settings Service
- `/api/v1/audit/**` → Audit Service
- `/api/v1/gateway/**` → Gateway management API, served by Gateway itself. Every route needs an admin-tenant token and a `gateway-*` permission: `gateway-config:read` for reads, `gateway-api:manage` for APIs, routes, clusters, and import, `gateway-subscription:manage` for subscriptions
- `/health` → Gateway liveness

A versionless public Gateway path requires `Api-Version` (`v1` for the current contract). A missing header returns `400 gateway.api_version_missing`. An invalid value returns `400 gateway.api_version_invalid`. Gateway strips `Api-Version` before proxying.

The domain routes above are onboarded APIs: rows in `gateway_db` that a background job loads into YARP. An onboarded API with `subscriptionRequired = true` also needs the `X-Blogopedia-Subscription-Key` header. Gateway strips that header before proxying and forwards `X-Blogopedia-Subscription-Id` instead. Key failures use the common error envelope:

- `401 gateway.subscription_key_missing` — the header is absent
- `401 gateway.subscription_key_invalid` — no subscription has that key
- `403 gateway.subscription_not_authorized` — the subscription is suspended, revoked, expired, or does not include this API
- `400 gateway.api_version_missing` — a versionless public path was called without `Api-Version`
- `400 gateway.api_version_invalid` — `Api-Version` is not a version such as `v1`
- `429 gateway.rate_limited` — a named rate limiter rejected the request

The subscription key is an extra gate, not a replacement for the user token. Routes that need a token still validate it.

IdentityServer public endpoints (separate host/port):

- `/.well-known/openid-configuration`
- `/connect/authorize`
- `/connect/token`
- `/connect/userinfo`
- `/connect/endsession`
- `/connect/revocation`
- `/user/account/login`, `/user/account/login-with-2fa`, `/user/account/register`, `/user/account/confirm-email`, `/user/account/resend-confirmation`, `/user/account/forgot-password`, `/user/account/reset-password`, `/user/account/logout`
- `/user/account/manage`, `/user/account/manage/change-password`, `/user/account/manage/phone`, `/user/account/manage/two-factor`, `/user/account/manage/author` (signed-in user-tenant session only)
- `/user/profile` (signed-in user-tenant session only)
- `/admin/account/login`, `/admin/account/login-with-2fa`, `/admin/account/forgot-password`, `/admin/account/reset-password`, `/admin/account/logout`
- `/admin/account/manage`, `/admin/account/manage/change-password`, `/admin/account/manage/phone`, `/admin/account/manage/two-factor` (signed-in admin-tenant session only)

Public GET routes (published content, search, public settings, ready covers and avatars, the anonymous comment preview) allow anonymous read. Attachment files need a signed-in token. All writes require a valid user access token. Admin routes require an admin-tenant token and the permission for that route. Creator write routes require a user-tenant token and the matching creator permission. Role names remain on the token; Gateway does not treat role presence as sufficient without the permission.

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

**AccountStatus** (user tenant): `PendingEmailConfirmation | PendingApproval | Active | Rejected | Deactivated`

**AccountType** (user tenant): `Reader | Author`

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
- `accountStatus: AccountStatus | null`, `accountType: AccountType | null` (user tenant only; additive)

**RegisterUserRequest** (posted by the register page form)

- `email`, `userName`, `password`, `displayName`
- `accountType: AccountType`
- `application: { motivation, topics[], portfolioUrl? }` — required when `accountType = Author`

**AuthorApplication**

- `applicationId: guid`, `userId`, `email`, `displayName`
- `source: Registration | Upgrade`
- `motivation: string`, `topics: string[]`, `portfolioUrl: string | null`
- `status: Pending | Approved | Rejected`
- `submittedAt`, `decidedAt`, `decidedBy`, `rejectionReason`

**AuthorApplicationDecision** (ADMIN)

- `decision: Approve | Reject`
- `reason: string | null` (required on Reject, 10–500 characters)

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
- User pages: login, register (Reader or Author), confirm email, resend confirmation, forgot/reset password, logout
- User Account Center pages (signed-in user only): overview with account status, change password, become an Author
- User profile page (signed-in user only): `/user/profile`, backed by Identity Service internal profile routes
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
- `POST /api/v1/identity/admin/accounts/user/{userId}/author-application/decision` — body `AuthorApplicationDecision` (`author-application:review`); only for a `Pending` application

Content Manager cannot call these write endpoints. After a successful write, Identity Server emits the account event. Identity Service then re-reads the store on the next directory or `/me` request.

### Events

- `AccountRegistered { userId, tenant, email, displayName, accountType, roles, permissions, occurredAt }`
- `AccountEmailConfirmed { userId, tenant, accountStatus, occurredAt }`
- `AccountRolesChanged { userId, tenant, roles, permissions, occurredAt }`
- `AccountDeactivated { userId, tenant, occurredAt }`
- `AccountActivated { userId, tenant, occurredAt }`
- `AccountLoggedIn { userId, tenant, clientId, occurredAt }`
- `AuthorApplicationSubmitted { applicationId, userId, email, displayName, source, submittedAt }`
- `AuthorApplicationApproved { applicationId, userId, email, displayName, decidedBy, occurredAt }`
- `AuthorApplicationRejected { applicationId, userId, email, displayName, reason, decidedBy, occurredAt }`

`permissions` on these events is the effective set after the write. Existing consumers that only read `roles` stay compatible. `displayName` and `accountType` on `AccountRegistered` are additive.

User-tenant email delivery events (consumed by Notification Service):

- `UserEmailConfirmationRequested { accountId, tenant, email, displayName, confirmUrl, expiresAt }`
- `UserPasswordResetRequested { accountId, tenant, email, displayName, resetUrl, expiresAt }`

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

### User profiles

Profile details are kept apart from the user tables. The `user_users_db` user row holds credentials, status, and roles only. Everything a person shows about themselves lives in the Identity Service `user_profiles_db` profile row, keyed by `sub` + `tenant`.

- **Where people edit it**: the Identity Server page `/user/profile`. It is separate from the Account Center (`/user/account/manage`), which covers security and account status. Both pages link to each other, and the User web account menu links to the profile page
- **Who owns the data**: Identity Service. The profile page reads and writes through `GET` and `PUT /internal/v1/identity/profiles/user/{userId}` using the `svc-identity-server` machine client, with `userId` taken from the signed-in Identity Server session, never from the form
- **Photo**: the page starts an avatar upload through Identity Server, which calls Media Service internal SAS routes with the owner id. The browser PUTs the file to the write SAS, Identity Server completes the upload, and Media Processor makes the square avatar and thumbnail. The profile then stores `avatarMediaId`. Replacing or removing a photo deletes the old asset
- **When the row appears**: Identity Service creates it from `AccountRegistered` with the registration display name, and still upserts on first `/me` if the event was missed
- **After a save**: Identity Service publishes `UserProfileUpserted`, refreshes the Redis cache for `/me` and author cards, and Search Indexer updates author names
- **Mobile**: opens `/user/profile` in the system browser. `PUT /api/v1/identity/me` stays for API clients

| Field | Rules | Public |
|---|---|---|
| `displayName` | Required, 2–60 characters | Yes, on comments and the author page |
| `headline` | Optional, up to 100 characters, for example "Food writer in Sydney" | Author page |
| `bio` | Optional plain text, up to 1000 characters | Author page |
| `avatarMediaId` | JPEG, PNG, or WebP, up to 2 MB | Yes, on comments and the author page |
| `location` | Optional, up to 80 characters | Author page |
| `websiteUrl` | Optional `https` URL | Author page |
| `socialLinks` | Optional `x`, `linkedin`, `github`, `instagram`; each an `https` URL on that network's domain | Author page |
| `preferredCategoryIds` | Optional, up to 10 active categories; drives the For you feed | No |

Reader profiles are not public pages. Author profiles feed the public author page and `AuthorCard`. Staff profiles in `admin_profiles_db` keep the existing `/me` contract; an admin profile page is deferred.

### Models

**UserProfile**

- `userId: string` (IdentityServer `sub`)
- `tenant: user | admin`
- `email: string`
- `userName: string`
- `displayName: string`
- `headline: string | null`
- `bio: string | null`
- `avatarMediaId: string | null`
- `location: string | null`
- `websiteUrl: string | null`
- `socialLinks: { x?, linkedin?, github?, instagram? }`
- `preferredCategoryIds: guid[]`
- `roles: string[]`
- `permissions: string[]`
- `createdAt`, `updatedAt`, `lastSeenAt`
- `isActive: bool`

**UpdateProfileRequest**

- `displayName`, `headline`, `bio`, `avatarMediaId`, `location`, `websiteUrl`, `socialLinks`, `preferredCategoryIds`

**AuthorCard** (user tenant only)

- `userId`, `displayName`, `headline`, `bio`, `avatarUrl`, `location`, `websiteUrl`, `socialLinks`, `postCount`

**UserDirectoryRow** (normal users)

- `UserProfile` plus `roleNames`, `accountStatus`, `accountType`, `lastLoginAt`, `lockoutEnd`

**AuthorApplicationRow**

- `AuthorApplication` (Identity Server contract) plus the applicant's `accountStatus` and `avatarUrl`

**StaffDirectoryRow**

- `userId`, `email`, `displayName`, `roles`, `permissions`, `isActive`, `lastLoginAt`

### HTTP contract

- `GET /api/v1/identity/me` — user or admin token with `profile:read-own`; returns `UserProfile` for the caller’s tenant, with account fields from the matching user store
- `PUT /api/v1/identity/me` — body `UpdateProfileRequest`; requires `profile:update-own`. The earlier `{ displayName, bio, avatarMediaId }` body stays valid because the new fields are optional
- `GET /api/v1/identity/authors/{userId}` — public `AuthorCard` from `user_profiles_db`
- `POST /api/v1/identity/authors/batch` — body `{ userIds: string[] }`; public; returns `AuthorCard[]`
- `GET /api/v1/identity/admin/users` — admin-tenant token with `user:list`; lists **normal user-tenant accounts**; query `q`, `role` (`USER` | `Content-Creator`), `isActive`, `accountStatus`, paging; returns paged `UserDirectoryRow`
- `GET /api/v1/identity/admin/users/{userId}` — `user:read`; one normal user
- `GET /api/v1/identity/admin/staff` — `staff:list`; lists admin-tenant staff
- `GET /api/v1/identity/admin/staff/{userId}` — `staff:list`
- `GET /api/v1/identity/admin/permissions` — `staff:list` or `account:assign-roles`; returns the permission catalog for a query `tenant`
- `GET /api/v1/identity/admin/roles` — same permission; returns roles and mapped permissions for a query `tenant`
- `GET /api/v1/identity/admin/author-applications` — `author-application:review`; query `status` (default `Pending`), `source`, `q`, paging; returns paged `AuthorApplicationRow`, oldest first
- `GET /api/v1/identity/admin/author-applications/{applicationId}` — `author-application:review`

Approve and reject are Identity Server writes under `/api/v1/identity/admin/accounts/**`. Identity Service only reads `AuthorApplication` rows from `user_users_db`.

Directory GETs compose Identity Service profile rows with user-store account rows. If a profile row is missing, Identity Service still returns the store account and creates the profile on the next `/me` for that user.

### Internal HTTP contract (client credentials, scope `identity.internal`)

- `GET /internal/v1/identity/authors/{userId}` — author card for Search Indexer
- `POST /internal/v1/identity/authors/batch` — body `{ userIds[] }`
- `GET /internal/v1/identity/recipients` — query `tenant=admin`, `role=Content-Manager|ADMIN`; returns `{ userId, tenant, email, displayName }[]` for Notification Dispatcher and the Notification Service author-application email
- Recipient lookup reads active admin-store users by role. It does not open Identity Server HTTP directory APIs.
- `GET /internal/v1/identity/profiles/user/{userId}` — `UserProfile` for the Identity Server profile page; only `client_id = svc-identity-server`
- `PUT /internal/v1/identity/profiles/user/{userId}` — body `UpdateProfileRequest`; only `client_id = svc-identity-server`. Same validation as `PUT /me`

### Events

- `UserProfileUpserted { userId, tenant, displayName, avatarMediaId, roles, permissions, occurredAt }`
- `UserDeactivated { userId, tenant, occurredAt }`

`permissions` and `avatarMediaId` on `UserProfileUpserted` are additive. Search Indexer can continue to consume `displayName` only.

Consumed: `AccountRegistered` (create the profile row), `AccountRolesChanged`, `AccountActivated`, `AccountDeactivated`, `AuthorApplicationApproved` (refresh roles and cache).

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

**PostStatusChange**

- `postId`, `fromStatus`, `toStatus`, `actorId`, `actorTenant`, `reason`, `occurredAt` — written on every editorial transition; feeds the author dashboard review timeline

### HTTP contract — public / reader

- `GET /api/v1/content/posts` — published cards; query `category`, `categories` (comma-separated ids, up to 10, used by the For you feed), `tag`, `authorId`, `featured`, paging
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
- `GET /api/v1/content/me/posts/summary` — `post:read-own`; `{ draft, submitted, inReview, published, rejected, unpublished, staleDrafts }` for the author dashboard (`staleDrafts` = drafts untouched for 14 days)
- `GET /api/v1/content/me/posts/activity` — `post:read-own`; latest `PostStatusChange` rows on own posts `{ postId, title, fromStatus, toStatus, reason, occurredAt }`, paging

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

### Stores and processing

- Metadata lives in Postgres `media_db`. Each `MediaAsset` row keeps owner, kind, status, content type, size, public Media Service URLs, dimensions, blob names, upload expiry, and failure reason
- Originals and derivatives live as private blobs in an Azure Blob container owned by Media Service. Local compose uses Azurite. Blob names stay inside Media Service; clients receive `/media/{mediaId}/file` and `/thumbnail` URLs
- Upload uses the central SAS pattern below. Media Service never accepts the original file body on a public or internal upload route
- Image processing is asynchronous and happens after complete stores the original. Media Processor Worker reads the original, writes thumbnail, square avatar, and cover derivatives back through Media Service, then marks `Ready` or `Failed`. PDF attachments skip image derivatives and become `Ready` after complete-time type and size checks
- `GET .../file` and `GET .../thumbnail` apply the access rule, then redirect to a short-lived read SAS. Clients never receive a storage account key

### Media SAS pattern

Media Service is the only SAS issuer. Admin SPA, User web, Mobile, and Identity Server all use this same sequence. No client, SPA, Identity Server, or worker mints a media SAS or holds the storage account key.

**Upload**

1. Caller starts an upload with `kind`, `fileName`, `contentType`, and `sizeBytes`
2. Media Service checks permission and declared type and size, creates `mediaId`, inserts `PendingUpload`, and returns a write-only SAS for one blob, about 10 minutes, plus required headers and `expiresAt`
3. Caller PUTs the bytes to that SAS URL on Azurite or Azure Blob Storage
4. Caller completes the upload
5. Media Service verifies the blob exists, checks real size and sniffed type, sets `Uploaded`, and publishes `MediaUploaded`
6. A sweeper deletes `PendingUpload` rows and blobs whose SAS expired without complete

**Download**

1. Caller requests `GET /media/{mediaId}/file` or `/thumbnail` through Gateway with `Api-Version: v1`. Media Service still serves `GET /api/v1/media/{mediaId}/file` and `/thumbnail`
2. Media Service applies the access rule
3. Media Service returns `302` to a read-only SAS for that one blob
4. Caller GETs the bytes from Azurite or Azure Blob Storage

**Callers**

- Admin SPA and Mobile: start, complete, metadata, and download auth go through Gateway `/media/**` with `Api-Version: v1`. The browser or app then PUTs or GETs the SAS URL
- User web browser: start, complete, metadata, and download auth go through same-origin `/media/**`. The Next.js server adds the session token, `Api-Version: v1`, and forwards to Gateway `/media/**`. The browser PUTs or GETs the SAS URL. Access tokens stay on the User web server. Other business APIs still use same-origin `/api/v1/**`
- Identity Server `/user/profile`: Identity Server starts and completes through internal Media routes with `svc-identity-server`. The profile page PUTs the photo to the write SAS
- Media Processor Worker: no SAS. It reads and writes bytes through Media Service internal routes

**Local and Azure**

- Azurite blob port stays reachable from the browser
- Blob CORS allows Admin SPA, User web, and Identity Server origins
- Production uses the Azure Blob endpoint and the same SAS flow
- User web allows the `MEDIA_PUBLIC_BLOB_ENDPOINT` origin in its Content Security Policy for SAS uploads and images
- SAS is scoped to one blob, write or read, short expiry, HTTPS in production

### Models

**MediaStatus**: `PendingUpload | Uploaded | Processing | Ready | Failed`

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

Allowed cover types: `image/jpeg`, `image/png`, `image/webp`. Max cover size 5 MB. Avatars use the same image types up to 2 MB and get a square derivative. Attachments also allow `application/pdf` up to 10 MB.

### HTTP contract

Media Service serves these routes at `/api/v1/media`. Public callers use Gateway `/media` with `Api-Version: v1`. Gateway rewrites `/media/<rest>` to `/api/v1/media/<rest>`.

- `POST /api/v1/media/uploads` — start SAS upload; body `kind`, `fileName`, `contentType`, `sizeBytes`; `media:upload-own` for owner uploads, including any authenticated user uploading `Avatar`; manager uploads use the same owner rule on their admin-tenant account; returns `mediaId`, write `uploadUrl`, required headers, `expiresAt`
- `POST /api/v1/media/{mediaId}/complete` — owner completes the SAS upload; Media Service verifies the blob and returns `MediaAsset`
- `GET /api/v1/media/{mediaId}` — metadata; public if attached to a published post or is a public avatar; otherwise owner/manager
- `GET /api/v1/media/{mediaId}/file` — `302` to a read SAS; same access rule, except `Attachment` files on published posts need any valid user-tenant or admin-tenant token (anonymous gets `401`)
- `GET /api/v1/media/{mediaId}/thumbnail` — `302` to a read SAS for the thumbnail, same access rule as metadata
- `DELETE /api/v1/media/{mediaId}` — owner if not referenced by a published post; manager with `media:manage` always
- `GET /api/v1/media/admin` — `media:manage`; query `ownerId`, `status`, paging

### Internal HTTP contract (scope `media.internal`)

- `GET /internal/v1/media/{mediaId}` — worker/service metadata
- `GET /internal/v1/media/{mediaId}/file` — original bytes for Media Processor Worker
- `PUT /internal/v1/media/{mediaId}/derivatives` — Media Processor stores thumbnail, square avatar, and cover blobs
- `POST /internal/v1/media/avatars/uploads` — start avatar SAS upload; body `ownerId`, `ownerTenant`, `fileName`, `contentType`, `sizeBytes`; only `client_id = svc-identity-server`; returns `mediaId`, write `uploadUrl`, required headers, `expiresAt`
- `POST /internal/v1/media/avatars/{mediaId}/complete` — only `client_id = svc-identity-server`; verifies the avatar blob and returns `MediaAsset`
- `PATCH /internal/v1/media/{mediaId}/processing` — Media Processor sets `Ready` or `Failed`

### Events

- `MediaUploaded { mediaId, ownerId, ownerTenant, kind, contentType }`
- `MediaProcessed { mediaId, thumbnailUrl, coverUrl, width, height }`
- `MediaProcessingFailed { mediaId, reason }`
- `MediaDeleted { mediaId }`

### Media failure scenarios and tests

Every failure below keeps the Blogopedia error envelope `{ traceId, code, message, details }`. Media Service owns the snake_case codes in its `Application/Errors` catalog. Failed complete or processing deletes untrusted blobs when the original must not be served, sets `Failed` when a row already exists, and stores `failureReason`.

| Scenario | Expected result | Tests |
|---|---|---|
| Start upload with no token | `401` `unauthorized` | Media Service integration; Postman |
| Start upload with a user token that lacks `media:upload-own` for that kind | `403` `forbidden`. `USER` may start `Avatar` only | Unit permission rules; integration; Postman |
| Start upload with missing `kind`, `fileName`, `contentType`, or `sizeBytes` | `422` `validation_failed` | Unit validators; integration |
| Start upload with a kind that rejects the declared type, or `sizeBytes` over the kind limit, or `sizeBytes` <= 0 | `422` `media_type_not_allowed` or `media_size_exceeded` | Unit validators; integration; Postman |
| Complete by a caller who does not own the asset | `403` `forbidden` | Integration; Postman |
| Complete unknown `mediaId` | `404` `not_found` | Integration |
| Complete before the blob PUT | `409` `media_blob_missing`. Row stays `PendingUpload` until expiry | Integration; Postman |
| Complete after the write SAS expired | `409` `media_upload_expired`. Sweeper later deletes the row and any blob | Unit sweeper; integration |
| Complete when the stored blob is over the kind size limit | `422` `media_size_exceeded`. Blob deleted, status `Failed` | Integration; Postman |
| Complete when sniffed bytes do not match the kind, including a renamed non-image or non-PDF | `422` `media_type_not_allowed`. Blob deleted, status `Failed` | Unit content sniffer; integration; Postman |
| Complete an asset that is already `Uploaded`, `Processing`, `Ready`, or `Failed` | `409` `conflict` | Integration |
| PUT with an expired, tampered, or wrong-blob write SAS | Azurite or Azure Blob rejects the PUT. Complete then returns `media_blob_missing` or `media_upload_expired` | Integration against Azurite |
| `GET` metadata, file, or thumbnail for unknown `mediaId` | `404` `not_found` | Integration |
| Anonymous `GET` attachment file | `401` `unauthorized` | Integration; Postman |
| `GET` file or thumbnail while status is `PendingUpload`, `Uploaded`, `Processing`, or `Failed` | `409` `media_not_ready` | Integration |
| Stranger `GET` of an unpublished cover, attachment, or a private asset | `403` `forbidden` | Integration; Postman for attachments |
| Delete by a non-owner without `media:manage` | `403` `forbidden` | Integration; Postman |
| Delete unknown `mediaId` | `404` `not_found` | Integration |
| User token on any `/internal/v1/media/**` route | `401` `unauthorized` | Integration |
| Internal avatar start or complete with a machine client other than `svc-identity-server` | `403` `forbidden` | Integration |
| Internal avatar start with a non-avatar kind or oversize avatar | `422` `media_type_not_allowed` or `media_size_exceeded` | Integration |
| Processor reads a missing original, or the image cannot be decoded | Status `Failed`, `MediaProcessingFailed` published, `failureReason` stored | Worker unit; Media Service integration |
| Processor derivative write or processing PATCH fails | Status `Failed`, `MediaProcessingFailed` published | Worker unit with fake Media client |
| Processing PATCH from a client other than `worker-media-processor` | `403` `forbidden` | Integration |
| Sweeper run | Expired `PendingUpload` rows and blobs are removed. `Uploaded`, `Processing`, `Ready`, and `Failed` rows stay | Unit sweeper; integration |
| Shared upload component start, SAS PUT, complete, or processing failure | The component shows the envelope `message` and leaves the previous ready asset in place | Component tests for the shared upload control |

Happy-path tests still cover start, SAS PUT, complete, processing to `Ready`, metadata, read SAS redirect, delete, and admin list. Postman collections in `docs/postman/media/` include a failure scenario collection for the public auth, validation, complete, and access cases above.

### Media onboarding

Media Service stays unpublished until these portal steps finish. `gateway_db` and `ids_config_db` are not edited from source. The local onboarding record below is complete.

**Identity console** (`/admin/identity`)

- Confirm or create API scope `media.internal`
- Confirm or create the API resource that carries `media.internal`
- Confirm or create confidential clients `svc-media` and `worker-media-processor` with `media.internal`
- Confirm or add `media.internal` on `svc-identity-server`
- Store generated secrets only in gitignored `deploy/.env`. Never record secret values

**Gateway SPA**

- Media Service must expose Swagger/OpenAPI JSON at `http://media-service:8080/openapi/v1.json`. `media-service` is already on `Gateway:OpenApiImport:AllowedHosts`
- APIs → **Import from OpenAPI** using that URL, name Media Service, public prefix `/media`, route mode `Operation`. Keep the imported PathPattern destination on `/api/v1/media`. Callers send `Api-Version: v1`
- Review every imported public route. Set policies from the Media HTTP contract: upload and complete need `media:upload-own`; admin list needs `tenant:admin|perm:media:manage`; metadata, file, and thumbnail follow the public and token rules in that contract. Untick any `/internal/v1/media/**` path if it appears
- Cluster destination `http://media-service:8080/`
- Save as draft, publish, confirm Live config, then verify a proxied call
- Create caller subscriptions in the same portal if the API requires a subscription key. Never print or commit the key

**Onboarded (local)**

- API slug `media`, public prefix `/media`, route mode `Operation`, cluster `media-cluster` → `http://media-service:8080/`. Public routes match `/media/...`. PathPattern forwards to `/api/v1/media/...`. Callers send `Api-Version: v1`
- Policies: `GET /media/admin` is `tenant:admin|perm:media:manage`; metadata, file, and thumbnail are `anonymous`; uploads, complete, and delete are `default` so both tenants reach Media Service, which enforces `media:upload-own` and `media:manage`
- Subscription `user-web` includes Media Service. The key lives in gitignored `deploy/.env` as `USER_WEB_GATEWAY_SUBSCRIPTION_KEY`
- Identity clients `svc-media` and `worker-media-processor` with `media.internal`; `svc-identity-server` with `identity.internal` and `media.internal`. Secrets live in gitignored `deploy/.env` as `SVC_MEDIA_CLIENT_SECRET`, `WORKER_MEDIA_PROCESSOR_CLIENT_SECRET`, and `SVC_IDENTITY_SERVER_CLIENT_SECRET`

SAS PUT and GET URLs are Azurite or Azure Blob addresses. They are not Gateway routes and are not imported from OpenAPI.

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
- `postAuthorId: string` (from the Content publication check; used for notifications and the author dashboard)
- `body: string` (max 2000)
- `status: CommentStatus`
- `createdAt`, `updatedAt`
- `moderatedBy: string | null`
- `moderationReason: string | null`

**CommentThreadItem**

- `Comment` plus `replies: CommentThreadItem[]` (one reply level in v1; deeper replies flatten under the root)

### HTTP contract

- `GET /api/v1/comments/posts/{postId}` — public for published posts; returns visible comments; hidden shown as tombstone without body. Anonymous callers get only the first `anonymousCommentPreviewCount` top-level comments (newest first, with their replies) plus `totalCount` and `isTruncated: true`. Signed-in callers get the full paged thread
- `GET /api/v1/comments/me/received` — user-tenant token with `post:read-own`; latest comments on the caller's posts (`postAuthorId = sub`), paging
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

**AuthorStats** (author dashboard)

- `from`, `to`
- `totals: { views, likes, comments, bookmarks }`
- `previousTotals: { views, likes, comments, bookmarks }` (same-length period before `from`)
- `series: { date, views, likes }[]`
- `lastFlushedAt`

**PostDailyStats** (stored)

- `postId`, `authorId`, `date`, `views`, `likes`, `comments`, `bookmarks`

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
- `GET /api/v1/engagement/me/author-stats` — user-tenant token with `post:read-own`; query `from`, `to` (max 90 days); returns `AuthorStats` for the caller's posts
- `GET /api/v1/engagement/me/author-stats/top-posts` — `post:read-own`; query `from`, `to`, `metric` (`views` | `likes`), `limit` (max 10); returns `{ postId, views, likes, comments, bookmarks }[]`

Engagement Service keeps a post-to-author map from `PostPublished`. Engagement Aggregator Worker writes `PostDailyStats` on every flush.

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
- `AuthorApplicationSubmitted`
- `AuthorApplicationApproved`
- `AuthorApplicationRejected`

**Notification**

- `notificationId: string`
- `userId: string`
- `tenant: user | admin`
- `type: NotificationType`
- `title: string`
- `body: string`
- `entityType: Post | Comment | AuthorApplication`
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
- Delivery uses pluggable `IEmailSender`. The first provider is Mailtrap SMTP from configuration. Local development uses the Mailtrap Local sandbox in compose
- A retry loop resends unsent history after SMTP or template failure
- SMS delivery uses pluggable `ISmsSender`. The first provider is Mailtrap SMS from configuration, with a Development logging sender as fallback. `AdminSecurityCodeIssued` routes to email or SMS by `channel`, and history records the channel
- Reserved inbox HTTP routes below stay unimplemented until the Mongo inbox slice

### HTTP contract

- `GET /api/v1/notifications` — auth with `notification:read-own`; own inbox for caller `userId` + `tenant`; query `unreadOnly`, paging
- `GET /api/v1/notifications/unread-count` — auth with `notification:read-own`
- `POST /api/v1/notifications/{notificationId}/read` — auth with `notification:read-own`; owner only
- `POST /api/v1/notifications/read-all` — auth with `notification:read-own`

### Recipient rules (dispatcher)

- `AuthorApplicationSubmitted` → all admin-tenant users with role `ADMIN`
- `AuthorApplicationApproved` / `AuthorApplicationRejected` → the applicant (`tenant = user`)
- `PostSubmitted` → all admin-tenant users with role `Content-Manager` or `ADMIN` (Identity Service store read through the internal recipients API)
- `PostPublished` / `PostRejected` / `PostUnpublished` → post author (`tenant = user`)
- `CommentCreated` with no parent → post author, unless commenter is the author
- `CommentCreated` with parent → parent comment author, unless same user

User-tenant account email (feature F02 and F07), sent by Notification Service consumers, not the dispatcher:

- `UserEmailConfirmationRequested` → confirmation link email
- `UserPasswordResetRequested` → reset link email
- `AuthorApplicationSubmitted` → email to every active `ADMIN` (from the Identity Service recipients API) with a link to the Admin SPA applications queue
- `AuthorApplicationApproved` → welcome-as-Author email to the applicant
- `AuthorApplicationRejected` → decision email with the reason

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
- `anonymousCommentPreviewCount: int` (default 3, 0–10; 0 hides comments from anonymous visitors)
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

List/detail pages need data from several services. Clients compose after Gateway calls; there is no separate BFF aggregator service in v1. Admin SPA and Mobile compose in the client. User web composes on its Next.js server: Server Components issue the same Gateway calls, in parallel where possible, using the session's user access token when the caller is signed in.

Recommended User post-detail sequence (`Client` is the User web server for User web, the app for Mobile):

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
  3. User web and Mobile begin duplicating non-trivial read composition logic, or
  4. SSR is adopted for public post SEO. **Triggered:** User web is a Next.js SSR app, and its server is the User-side BFF. It composes Gateway calls for its own pages only; it is not a shared aggregation service for Mobile.
- **Security BFF (confidential OIDC client +** `HttpOnly` **cookie session)**:
  - **User web — adopted**: the Next.js server is the confidential client `blogopedia-user-web` (Authorization Code + PKCE + client secret), keeps tokens in a Redis session behind an `HttpOnly` `SameSite=Lax` cookie, and forwards browser `/api/v1/`** calls to Gateway with the bearer token. Gateway routes, YARP policies, and downstream permission checks are unchanged. See [`user-web-implementation-plan.md`](user-web-implementation-plan.md).
  - **Mobile — not used**: Mobile is native and uses system-browser PKCE with `blogopedia-mobile`, so a cookie BFF does not apply.
  - **Admin SPA — harden first, decide before rendering user-authored post bodies**: Admin tokens carry high-impact permissions (`account:assign-roles`, `account:activate`, `staff:manage`, `settings:update`) while the review queue and manager post editor render untrusted user-tenant content. Before connecting real post bodies to Admin SPA, enforce strict CSP + Trusted Types, sanitize rendered Markdown, keep admin access-token and absolute refresh-token lifetimes short, and decide whether to add an Admin-only security BFF for defense in depth.
  - **Shape if Admin security BFF is adopted**: serves Admin SPA from its own origin, replaces public `blogopedia-admin-spa` with a confidential client registered in the Identity console, stores tokens server-side behind an `HttpOnly` `SameSite` cookie, and forwards `/api/v1/`** to Gateway with the bearer token. Gateway routes, YARP policies, and downstream permission checks stay unchanged. Confirm Duende.BFF licensing before choosing Duende.BFF over custom OIDC cookie + YARP token forwarding.

## Event catalog (MassTransit)

Producers and consumers:

- IdentityServer → account events (including `AccountEmailConfirmed`) → Identity Service, Audit Projector
- IdentityServer → `AuthorApplicationSubmitted`, `AuthorApplicationApproved`, `AuthorApplicationRejected` → Notification Service, Notification Dispatcher, Identity Service, Audit Projector
- IdentityServer → `AdminTwoFactorCodeIssued`, `AdminPasswordResetRequested`, `AdminSecurityCodeIssued`, `AdminAccountSecurityChanged`, `UserEmailConfirmationRequested`, `UserPasswordResetRequested` → Notification Service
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
- Media asset metadata: `media_db`
- Likes, bookmarks, durable counters: `engagement_db`
- Settings: `settings_db`
- Audit: `audit_db`
- Gateway APIs, routes, clusters, subscriptions, hashed keys, and config version: `gateway_db` (Gateway only)

Other stores:

- Comments: MongoDB `comment_db`
- Notifications inbox: MongoDB `notification_db`
- Notification email history and HTML templates: Azure Table Storage and Azure Blob Storage, emulated locally by Azurite
- Media binaries (originals, thumbnails, square avatars, covers): Azure Blob Storage container owned by Media Service, emulated locally by Azurite
- Search documents: Elasticsearch `blogopedia-posts`
- Application logs: Elasticsearch log indices, one index pattern per process
- Hot cache and counters: Redis
- User web server-side sessions: Redis keys under `user-web:session:` (User web only)
- Traces: Jaeger, fed by OpenTelemetry OTLP from each host and worker

Each service owns its store. Identity Server is the only **writer** and migrator of `ids_config_db`, `ids_operational_db`, `user_users_db`, and `admin_users_db`. Identity Service is the only process that opens `user_profiles_db` and `admin_profiles_db`. Media Service is the only process that opens Postgres `media_db` and the media blob container. Identity Service is also a **read-only** consumer of the two tenant user stores so profile and directory APIs can load account and user details without turning Identity Server into a directory service.

No other domain service or worker opens the tenant user stores. Those callers use Identity Service HTTP. No shared tables. Cross-service references use ids (`userId`, `tenant`, `postId`, `mediaId`). Password hashes and grant data stay inside Identity Server.

This read exception is limited to Identity Service because that service is the identity-facing product API already split from Identity Server in the present solution. It keeps Blogsphere’s dual user-store idea, while leaving Blogopedia profile data in Identity Service.

## What is deferred

- Push notifications
- Editorial and comment email fan-out (the in-app inbox is feature F17)
- Follow graph / personalized feed
- Multi-level nested comments beyond one reply level
- BFF services: aggregation BFF (only if triggered by the criteria under Cross-service read composition) and optional Admin-only security BFF (decided before Admin SPA renders user-authored post bodies)
- External social login providers
- Authenticator apps and recovery codes
- Per-user permission overrides
- Custom roles beyond `USER`, `Content-Creator`, `Content-Manager`, `ADMIN`, `Identity-Admin`, and `Gateway-Admin`
- ADMIN UI to edit role-permission maps; v1 seeds system maps and assigns roles only
- Email address change for user-tenant accounts, and automatic cleanup of accounts that never confirm their email
- Re-applying as an Author after a rejection (ADMIN can activate the account as a Reader, then the Reader can apply again)
- Admin staff profile page in Identity Server (staff keep the `/me` contract)
- Reading history, follows, and a metered paywall for anonymous visitors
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
- `src/webapps/admin-spa`, `src/webapps/gateway-spa` (Angular), `src/webapps/user-web` (Next.js, replacing the Angular `src/webapps/user-spa` scaffold), `src/webapps/design-system`
- `deploy/docker-compose.yml` — IdentityServer, Gateway, services, workers, clients, Postgres, MongoDB, Redis, RabbitMQ, Azurite, Elasticsearch, Jaeger

Identity Server stays a Duende host project, not a domain-service 4-layer API. Identity Service stays the 4-layer domain API that reads the user stores and owns profile data. Mobile remains a later client.

Identity Server delivery status is tracked in [`identity-server-implementation-plan.md`](identity-server-implementation-plan.md). Remaining Identity Server work is delivered through features F02 (registration and activation), F05 (profile page), F06 (account management), and F07 (author approval) in the [Feature roadmap](#feature-roadmap).
