# User web implementation plan

This tracker sits beside [`blogopedia-build-plan.md`](blogopedia-build-plan.md). It replaces the Angular `src/webapps/user-spa` scaffold with a Next.js app, `src/webapps/user-web`, so that public Blogopedia pages are server-rendered and indexable. The build plan stays the architecture and contract source. This file records the User web decisions, phases, and status.

Scope of this plan is the foundation: scaffold, tooling, blog boilerplate pages on mock data, authentication, data access, state, SEO plumbing, observability, container, and CI. Final page design is out of scope until the Stitch wireframes and screens are shared. Screens are then built feature by feature from the [feature roadmap](blogopedia-build-plan.md#feature-roadmap).

## Why Next.js

- Public posts, categories, tags, and author pages must return complete HTML with per-page metadata, Open Graph tags, structured data, and a sitemap. A client-rendered SPA does not give search engines and link previews that reliably.
- The build plan already names SSR for public post SEO as the trigger for a User-side BFF. The Next.js server takes that role, so tokens stay on the server.
- Admin SPA and Gateway SPA stay Angular. They are behind login and do not need SEO.

## Decisions

| Topic | Decision | Reason |
|---|---|---|
| Location and names | `src/webapps/user-web`, compose service `user-web`, image `blogopedia-user-web`, host port `4201` (remapped `4301`). The Angular `user-spa` folder is deleted in phase 1 | The app is no longer a SPA. Keeping the ports keeps local URLs stable |
| Framework | Next.js 16 App Router, React 19, TypeScript `strict`, Turbopack, React Compiler. Pin exact versions at scaffold time (16.5.3 and 19.3.1 on 19 Dec 2026) | Current stable major with Server Components, Server Actions, and Cache Components |
| Package manager | npm with a `packageManager` field, Node 24 | Same as the other webapps and CI |
| Rendering | Server Components by default. A file becomes a Client Component (`'use client'`) only for state, effects, or browser events | Smaller bundles and full HTML for crawlers |
| Caching | `cacheComponents: true`. Public reads use `'use cache'` with `cacheLife` and `cacheTag`. Personalized fragments (liked by me, bookmark state, unread count) stream inside `<Suspense>` | Static shell plus streamed personal data on the same page |
| Authentication | The Next.js server is a confidential OIDC client `blogopedia-user-web` (tenant `user`): authorization code with PKCE and a client secret, using `openid-client` 6. Tokens never reach the browser | Server rendering of signed-in pages needs the token on the server. Keeps tokens out of reach of XSS. Auth.js v5 is still beta |
| Session | Opaque `HttpOnly` cookie holding a random session id. Tokens and the user summary live in Redis under `user-web:session:{id}` | Access tokens with permission claims can exceed cookie limits. Server-side sessions allow logout and revocation |
| API path from the browser | Browser code calls same-origin `/api/v1/**` for versioned Gateway APIs, and same-origin `/media/**` for Media. A route handler attaches the bearer token and correlation id and forwards to Gateway. Media forwards add `Api-Version: v1` and call Gateway `/media/**` | No tokens in the browser, no CORS. Domain services are still reached through Gateway only |
| API path from the server | Server Components, Server Actions, and route handlers call Gateway on the compose network through one `server-only` Gateway client | One place for base URL, bearer, correlation, timeouts, and error envelope parsing |
| State | Redux Toolkit with RTK Query, one store per request, created in a client `StoreProvider`. Server data enters the store as preloaded state. Redux is never used inside Server Components | Official Next.js App Router pattern. No shared store across requests |
| Mutations | Server Actions for form submissions that change server-rendered pages (draft save, submit, comment, profile), validated with Zod and followed by `updateTag` or `revalidateTag`. RTK Query mutations for instant toggles (like, bookmark, mark read, suggestions) with optimistic updates | Each kind of write has one clear path |
| Styling | Load `src/webapps/design-system/styles/index.scss` once in the root layout. Use `bp-*` classes and `--bp-*` tokens. Component styles are CSS Modules (`*.module.scss`) that use tokens only | One green theme across all Blogopedia UIs |
| Not allowed in styling | Tailwind, CSS-in-JS runtimes, Angular Material, component libraries with their own theme, hex values in feature files | Design-system guardrails. CSS-in-JS runtimes also conflict with Server Components |
| UI primitives | Radix UI Primitives (unstyled) for dialog, dropdown menu, popover, tabs, and toast, styled with `bp-*` classes | Accessible behavior without a second visual system |
| Icons | `bp:*` 1.5px stroke SVGs as React components in `src/components/icons` | Same icon language as Admin SPA |
| Fonts | `next/font/google` Titillium Web 400, 600, 700, wired into `--bp-font-sans` | Self-hosted font, no layout shift, same type as the design system |
| Images | `next/image` with a loader for Media Service URLs served through Gateway | Responsive images and Core Web Vitals |
| Markdown | Rendered on the server with `react-markdown`, `remark-gfm`, and `rehype-sanitize` | User-authored content is untrusted. No `dangerouslySetInnerHTML` with raw content |
| Security headers | `src/proxy.ts` sets a per-request CSP nonce (`script-src 'nonce-…' 'strict-dynamic'`, `frame-ancestors 'none'`). `next.config.ts` sets the other security headers. Mutating `/api/v1` calls check `Origin` | Defense in depth for a site that renders user content |
| Configuration | Environment variables validated with Zod at startup in `src/lib/config`. Secrets never use the `NEXT_PUBLIC_` prefix | Fails fast and keeps secrets out of the client bundle |
| Observability | `instrumentation.ts` registers the OpenTelemetry Node SDK, OTLP to Jaeger, service name `Blogopedia.UserWeb`. Structured JSON logs to stdout with `pino`, carrying the correlation id. `X-Correlation-Id` is created or forwarded on every Gateway call | Joins the existing Jaeger and log pipeline. Tokens, codes, and secrets are never logged |
| Testing | Vitest, React Testing Library, and MSW for unit and component tests. Playwright for E2E against the compose stack. `tsc --noEmit`, ESLint flat config with `eslint-config-next`, Prettier | Fast unit loop plus real browser checks |
| Container | `output: 'standalone'`, Node 24 Alpine runtime stage, non-root user, port 8080, health route `/api/health` | Small image. Runs the Node server rather than nginx |

## Architecture

```mermaid
flowchart LR
  Browser[Browser]
  UserWeb[UserWebNextServer]
  Ids[IdentityServer]
  Gateway[YarpGateway]
  Redis[(Redis sessions)]
  Apis[DomainApis]

  Browser -->|"HTML, Server Actions, /api/v1"| UserWeb
  Browser -->|"login and register pages"| Ids
  UserWeb -->|"code exchange, refresh, revoke"| Ids
  UserWeb -->|"bearer user token"| Gateway
  UserWeb --> Redis
  Gateway --> Apis
```

Request flows:

1. Anonymous public page: a Server Component calls Gateway without a token through a cached fetcher tagged by entity. The response is HTML with metadata and JSON-LD.
2. Signed-in page: `src/proxy.ts` sends a visitor without a session cookie to `/auth/login?returnUrl=…`. The route group layout loads the session, refreshes the access token when it is close to expiry, checks the required permission, and renders with data fetched using the bearer token.
3. Client interaction: an RTK Query endpoint calls `/api/v1/...`. The route handler reads the session, adds the bearer token and correlation id, forwards to Gateway, and returns Gateway's status and envelope unchanged.

Issuer split: inside compose the server reaches Identity Server at `http://identity-server:8080`, but tokens carry the browser-facing issuer `http://localhost:${IDENTITY_SERVER_PORT}`. The OIDC client discovers metadata over the internal URL, sends the browser to the public `authorize` and `endsession` endpoints, and validates the public issuer. This is the same split Gateway uses (`Gateway__Authentication__ValidIssuers`).

## Authentication and session

- Auth routes are route handlers under `/auth`: `/auth/login`, `/auth/callback`, `/auth/logout`. `/api/v1/**` stays reserved for the Gateway proxy. `/media/**` is the same-origin Media proxy.
- Login stores `state`, `nonce`, the PKCE verifier, and the return URL in a short-lived encrypted cookie, then redirects to `/connect/authorize` with `client_id=blogopedia-user-web`. Identity Server routes the visitor to `/user/account/login` from the client's `tenant` property.
- Register links point to Identity Server `/user/account/register`. User web never builds login, register, forgot-password, or reset-password forms.
- Callback validates `state` and the return URL (relative paths only), exchanges the code, creates the Redis session, and sets cookie `bp_user_session` (`HttpOnly`, `SameSite=Lax`, `Secure` outside localhost, path `/`).
- The session stores access token, refresh token, id token, expiry, and a user summary: `sub`, `name`, `email`, `roles`, `permissions`. Its TTL follows the refresh token's absolute lifetime.
- Refresh uses one-time rotating refresh tokens behind a per-session Redis lock so parallel requests do not reuse a spent token.
- Logout deletes the session, revokes the refresh token at `/connect/revocation`, and redirects to `/connect/endsession` with `id_token_hint`.
- Permission gating: `src/proxy.ts` checks only that a session exists. Route group layouts check permissions on the server (`requirePermission('post:create')`). Client components hide actions with a `selectHasPermission` selector. Gateway and the domain services still enforce every permission.

## Routes

Placeholder routes come from the screens listed for the User app in the build plan. Final paths are confirmed when the Stitch screens arrive. After that, these paths are public URLs and fall under the no-breaking-changes rule.

| Route group | Routes | Access |
|---|---|---|
| `(public)` | `/`, `/posts/[slug]`, `/categories/[slug]`, `/tags/[slug]`, `/authors/[userId]`, `/search`. Listing pages sit in the nested `(browse)` group; `/posts/[slug]` has its own layout for the article header | Anonymous |
| `(account)` | `/me/bookmarks`, `/notifications` | Signed in, user tenant |
| `(studio)` | `/studio` (author dashboard), `/studio/posts`, `/studio/posts/new`, `/studio/posts/[postId]` | Signed in with `post:create` and `post:read-own`. Readers see a become-an-author prompt |

Profile editing (`/user/profile`), the account center (`/user/account/manage`), and registration (`/user/account/register`) are Identity Server pages. The User web account menu links to them. Anonymous visitors get the limited experience defined in the build plan's [Public and member experience](blogopedia-build-plan.md#public-and-member-experience).
| System | `not-found`, `error`, `global-error`, `loading`, `sitemap.ts`, `robots.ts`, `manifest.ts`, `opengraph-image` | — |
| Handlers | `/auth/login`, `/auth/callback`, `/auth/logout`, `/api/v1/[...path]`, `/api/health` | — |

## Folder layout

```text
src/webapps/user-web/
  next.config.ts
  src/proxy.ts                     # session presence check, CSP nonce
  instrumentation.ts               # OpenTelemetry registration
  public/
  src/
    app/
      layout.tsx                   # html shell, fonts, design system, StoreProvider
      (public)/ (account)/ (studio)/
      auth/login|callback|logout/route.ts
      api/v1/[...path]/route.ts    # Gateway proxy with bearer
      api/health/route.ts
      sitemap.ts robots.ts manifest.ts not-found.tsx error.tsx global-error.tsx
    features/<feature>/
      components/                  # feature UI, server and client
      server/                      # loaders and Server Actions (server-only)
      state/                       # slice and injected RTK Query endpoints
      types.ts
    components/
      layout/                      # header, footer, navigation chrome
      ui/                          # shared primitives on bp-* classes
      icons/                       # bp:* stroke SVG components
    lib/
      auth/                        # OIDC client, session store, refresh, permissions
      gateway/                     # server-only Gateway client and envelope types
      config/                      # Zod-validated environment
      seo/                         # metadata builders, JSON-LD
      observability/               # logger, correlation id
      markdown/                    # sanitized renderer
    store/
      store.ts                     # makeStore(preloadedState)
      store-provider.tsx           # per-request store, client component
      hooks.ts                     # useAppDispatch, useAppSelector, useAppStore
      gateway-api.ts               # RTK Query base API on /api/v1
      slices/                      # session, ui
    mocks/                         # typed fixtures for the phase 1 boilerplate, removed by phase 3
    styles/
      globals.scss                 # design-system entry plus app density
  tests/
    e2e/                           # Playwright
```

`<feature>` is the plural product area, for example `posts`, `comments`, `bookmarks`. Shared code moves to `components/` or `lib/` only when two features use it.

## Redux rules

- `makeStore` builds a new store per request. `StoreProvider` creates it once with `useRef` and accepts `preloadedState` from the root layout (session summary, permissions).
- Root slices: `session` (signed-in flag, user summary, permissions) and `ui` (navigation drawer, toasts). Feature slices live in `features/<feature>/state`.
- One RTK Query `gatewayApi` with `baseUrl: '/api/v1'` and tag types. Features add endpoints with `injectEndpoints`. Mutations invalidate tags or use `onQueryStarted` for optimistic updates.
- No tokens, secrets, or raw Gateway errors in Redux state. Selectors are memoized with `createSelector`.
- Do not copy data into Redux that a Server Component already renders, unless the client has to change it.

## SEO

- `generateMetadata` on every public page: title template `%s · Blogopedia`, description from the post summary, canonical URL, Open Graph and Twitter cards, `article:published_time` and `article:author`. Canonical, Open Graph, sitemap, and robots URLs read the runtime `SITE_URL`, so one image can serve `http://localhost:4201` in development and the published host port in compose.
- JSON-LD: `BlogPosting` for posts, `Person` for authors, `BreadcrumbList` for category and tag pages.
- `sitemap.ts` lists published posts, categories, tags, and authors through Gateway. It switches to `generateSitemaps` when one file would pass 50,000 URLs.
- `robots.ts` disallows `/me`, `/studio`, `/notifications`, `/auth`, and `/api`. Search result pages are `noindex, follow`.
- Dynamic `opengraph-image.tsx` for posts.
- Unpublished or missing posts call `notFound()` so crawlers get a 404.
- Public data uses time-based `cacheLife` with tags `posts`, `post:{slug}`, `category:{slug}`, `tag:{slug}`, `author:{userId}`. Writes made through User web call `updateTag`. Revalidation triggered by events from other services is deferred.
- Target on post detail with the mobile Lighthouse profile: SEO at least 95, Performance at least 90, Accessibility at least 95.

## Changes outside the app

- Identity console (with `.cursor/skills/blogopedia-platform/SKILL.md#identity-config`, never code): register `blogopedia-user-web` from the confidential web app template. Tenant `user`, `authorization_code` with PKCE, one client secret kept in the compose env file and never committed, scopes `openid profile email roles permissions blogopedia.api offline_access`, redirect URIs `http://localhost:4201/auth/callback` and `http://localhost:4301/auth/callback`, post-logout URIs `http://localhost:4201` and `http://localhost:4301`, one-time refresh tokens, no CORS origins. This needs the user tenant from roadmap feature F02, which registers the client. F03 wires User web to it.
- `Blogopedia.Contracts.Constants.Clients`: add `UserWeb = "blogopedia-user-web"`. This is additive. Identity Server already resolves the tenant from the client `tenant` property, so its login code needs no change.
- The seeded `blogopedia-user-spa` client and `Clients.UserSpa` stay for now because seeded clients cannot be deleted from the console. No app uses them after this plan. Removal is deferred.
- Gateway: no route or policy change. Tokens arrive with `client_id = blogopedia-user-web`. No CORS entry is needed because the browser only calls User web.
- Compose: replace `user-spa` with `user-web`. Build context `src/webapps`, joins `blogopedia-edge` and `blogopedia-internal`, depends on healthy `gateway`, `identity-server`, and `redis`, healthcheck on `/api/health`, env for Gateway and Identity Server internal URLs, public issuer, client id, client secret, session secret, Redis connection, and OTLP endpoint.
- CI: image `blogopedia-user-spa` becomes `blogopedia-user-web`. The test job runs `npm run lint`, `npm run typecheck`, and `npm test` for User web. Playwright runs only in the compose E2E job.
- Postman: `docs/postman/identity-server/05-user-web-login-authorization-code.postman_collection.json` with the client secret as an empty `secret` variable, plus `06-user-optional-2fa-pages` for the Identity Server 2FA page checks.
- README: replace the `user-spa` Angular entries with `user-web` in phase 1.

## Phases

### Phase 1. Scaffold, tooling, and blog boilerplate (roadmap F00)

No authentication, no backend change, and no final page design. Pages are a working blog skeleton on mock data that the Stitch screens restyle later.

- [x] Delete `src/webapps/user-spa` and create `src/webapps/user-web` with TypeScript, App Router, `src/` directory, ESLint, Turbopack, and no Tailwind
- [x] `next.config.ts`: `output: 'standalone'`, `reactCompiler`, `cacheComponents`, `partialPrefetching`, `typedRoutes`, `turbopack.root` set to `src/webapps` so the design system resolves, security headers, `images` settings for Media URLs
- [x] Root layout with Titillium Web through `next/font`, `styles/globals.scss` importing the design-system entry, and the `StoreProvider`
- [x] Folder skeleton from this plan, Redux store with `session` and `ui` slices, empty `gatewayApi`
- [x] Zod environment schema, `server-only` Gateway client with correlation id and envelope parsing
- [x] `instrumentation.ts` with OpenTelemetry to Jaeger (off unless configured), `pino` logger
- [x] Typed mock fixtures in `src/mocks` shaped like the Content Service `PostCard`, `PostDetail`, `Category`, and `Tag` contracts, plus author summaries. Page loaders in `features/<feature>/server` return them through the signatures the Gateway calls will use, so roadmap F11 replaces only the loader bodies
- [x] Shared layout in `components/layout`: header with brand, primary navigation (Home, categories, search), Register link to Identity Server `/user/account/register`, disabled Sign in button until phase 2, footer, and a mobile navigation drawer built on Radix Dialog
- [x] `(public)` pages: home feed with a featured post and paged post cards, post detail (byline, cover placeholder, category, tags, body as plain paragraphs, empty comments area), category, tag, and author listings, and search filtering the fixtures by `q`
- [x] `(account)` and `(studio)` pages with empty states: `/me/bookmarks`, `/notifications`, `/studio`, `/studio/posts`, `/studio/posts/new`, `/studio/posts/[postId]`. They stay open until phase 2 adds protection
- [x] `not-found`, `error`, `global-error`, and `loading` pages. Unknown post, category, tag, or author slugs call `notFound()`
- [x] Title template and per-page `generateMetadata` from the fixtures, `/api/health`, `robots.ts`, and a `sitemap.ts` over the fixtures
- [x] Shared UI primitives in `components/ui` (post card, empty state, pagination) on `bp-*` classes and `--bp-*` tokens only
- [x] Vitest, React Testing Library, MSW, and Playwright configuration. Component tests for the post card and loaders; a Playwright smoke test that walks home, post, category, and search
- [x] Multi-stage Dockerfile and `.dockerignore`, compose `user-web` service replacing `user-spa`, CI skill image and npm test steps, README
- [x] Done when `npm run lint`, `npm run typecheck`, `npm test`, and `npm run build` pass, the container reports healthy, and desktop and mobile layouts are checked

### Phase 2. Server-side authentication (roadmap F03)

- [x] `blogopedia-user-web` client registered in the Identity console, secret stored outside the repo
- [x] `Clients.UserWeb` constant
- [x] `openid-client` login, callback, and logout handlers with the issuer split
- [x] Redis session store, refresh with lock, revocation on logout
- [x] `src/proxy.ts` protection for `(account)` and `(studio)`, CSP nonce
- [x] `/api/v1/[...path]` proxy with bearer, correlation id, `Origin` check, and pass-through status and envelope
- [x] Session preload into Redux, `requirePermission` and `selectHasPermission`
- [x] Tests: session and refresh units, proxy handler. Playwright covers the Sign in link and anonymous `/me/bookmarks` redirect. Browser verification covers full Reader sign-in, optional 2FA, return URL, and sign-out
- [x] Postman collection for the User web login

### Phase 3. Data and SEO plumbing (with roadmap F11)

- [ ] Typed cached Gateway fetchers with cache tags, replacing the phase 1 mock loaders
- [ ] Metadata builders, JSON-LD helpers, sitemap from Gateway, post Open Graph image
- [ ] Sanitized Markdown renderer with tests against script, event-handler, and `javascript:` payloads
- [ ] `next/image` loader for Media Service URLs
- [ ] Lighthouse check of the post detail page

### Phase 4. Screens (with roadmap features)

- [x] Public chrome and reading pages restyled to the Stitch "Blogopedia Home" and "Blogopedia Article" desktop and mobile screens (`screens/blogopedia-home-*`, `screens/blogopedia-article-*`): header with active nav and article context bar, footer, page intro, topic pills, featured essay card with token-drawn cover, compact mobile post cards, pagination, and the article reading sheet. Category, tag, search, and author pages reuse the same primitives. Reference: `.cursor/skills/blogopedia-frontend/user-web-blog.md`
- [ ] Remaining screens (sign-in states, studio, bookmarks, notifications, author dashboard) wait for their Stitch screens

Each remaining screen restyles or replaces its phase 1 boilerplate page inside its roadmap feature (F03 shell and sign-in, F09 studio drafts, F11 public pages and member extras, F12 comments, F13 likes and bookmarks, F14 author dashboard, F15 search, F16 public settings, F17 notifications) and follows that feature's definition of done. Profile editing, registration, and the account center are Identity Server pages, so User web only links to them.

## Status

| Phase | Status |
|---|---|
| 1. Scaffold, tooling, and blog boilerplate | Done (roadmap F00) |
| 2. Server-side authentication | Done (roadmap F03) |
| 3. Data and SEO plumbing | Pending, lands with F11 |
| 4. Screens | In progress: home and article screens done on mock data; other screens wait for Stitch |

## Deferred

- Revalidation triggered by content events (an internal revalidate endpoint called by a worker)
- Removing the seeded `blogopedia-user-spa` client and `Clients.UserSpa`
- Internationalization
- Offline support and installable PWA
- Edge runtime deployment. v1 runs the Node runtime in compose
