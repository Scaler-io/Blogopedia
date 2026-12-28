---
name: blogopedia-frontend
description: Implements Blogopedia frontend work and the shared green design system, covering Angular 22 NgModule Admin SPA and Gateway SPA, the Next.js App Router User web at src/webapps/user-web with SSR, server-side OIDC session, Redux Toolkit, and RTK Query, and Identity Server page styling. Use when adding or changing SPA screens, routes, modules, guards, Material usage, frontend services, User web pages, layouts, metadata, sitemap, Server Components, Server Actions, route handlers, Redux slices, RTK Query endpoints, auth or session code, replacing the old user-spa scaffold, or changing UI, layout, CSS, SCSS, CSS Modules, assets, visual components, the Admin SPA shell and dashboard, or Identity Server login, register, forgot-password, and reset-password screens.
---

# Blogopedia frontend

Read the section for the app you are changing, and [Design system](#design-system) before any visual change.

## Angular SPAs

This section covers the Angular apps: Admin SPA and Gateway SPA. User web is a Next.js app; use [User web](#user-web) for it, and do not add Angular code to the old `user-spa` scaffold.

### Before coding

1. Decide the app: Admin SPA or Gateway SPA (both `admin` tenant).
2. Read the current feature folder, `AppMaterialModule`, `SharedModule`, and `src/styles.scss`.
3. Confirm the screen talks to Gateway, never to a domain service directly.
4. Read [Design system](#design-system) before any visual change. For auth-adjacent or form-heavy UI, also read [auth-portal.md](auth-portal.md) and the matching files under `screens/`. For Admin SPA shell, dashboard, or new admin screens, read [admin-dashboard.md](admin-dashboard.md) and `screens/dashboard-desktop|mobile`.

### Layout to follow

Mirror Ecoeden-style structure:

- `src/app/core` for auth, guards, interceptors, API clients
- `src/app/shared` for reusable UI and `SharedModule`
- `src/app/features/<feature>` for screens
- `src/app/layout` for shell chrome
- `src/assets/images` for images
- `src/assets/styles` for SPA density only

### Implementation rules

- Keep NgModule components (`standalone: false`).
- Import Material only through `AppMaterialModule` / `SharedModule`.
- Use the shared design system for look and spacing.
- Admin SPA, Gateway SPA, and User web may differ in density and navigation. They share theme tokens.
- Unauthenticated visits redirect to Identity Server. Do not rebuild login, forgot password, or reset password inside either SPA.
- SPA and mobile OIDC clients, redirect URIs, post-logout URIs, CORS origins, and scopes are configured in the Identity console through the Chrome DevTools MCP with [Identity config](../blogopedia-platform/SKILL.md#identity-config). Do not change `IdentityCatalog` or Identity Server appsettings to add a new SPA port or callback. The SPA environment only holds the authority URL, `client_id`, and scopes; never a secret.
- SPA headers, cards, fields, alerts, and empty states follow the same green editorial language as the Stitch auth screens: `paper` canvas, `surface` cards, hairline `line` borders, `nav` header, accent actions, sentence-case copy.
- Keep Blogopedia product names. Do not ship Leafline branding or Tailwind from the Stitch HTML.
- Build the touched SPA after the change.

### Admin SPA structure

The Admin SPA follows the Blogsphere management web app layout. Add new screens the same way:

- `core/model` for view models, `core/constants/navigation.constants.ts` as the single menu and placeholder-route source, `core/auth` for OIDC and permissions, `core/guards` for functional guards and `AdminRouteData`.
- `core/services/interface/<name>-service.interface.ts` declares the service and its `InjectionToken`. `core/services/mock/` holds dummy data until the Gateway API exists. The feature module provides the token, so swapping mock for real is one provider line.
- `state/<slice>/<slice>.action|reducer|selector|effect.ts` with NgRx creators (`createAction`, `createReducer`, `createSelector`, `createEffect`). Root slices go in `store/app.state.ts`; feature slices use `StoreModule.forFeature` in the feature module.
- Components are OnPush and zoneless: `input()`, `output()`, `computed`, `store.selectSignal`. Each shared component has its own NgModule re-exported by `SharedModule`.
- Routed screens read `title`, `description`, and `icon` from route `data` and render `<admin-page-header>` inside `<div class="admin-page">`.
- Motion uses Angular animations from `shared/animations/admin.animations.ts` (`pageTransition`, `staggerIn`, `fadeIn`, `expandCollapse`). The shell already fades each route in. For a screen's content, add `animations: [staggerIn]`, bind `[@staggerIn]="<list length>"` on the container, and give the children a `reveal` class. Add `@fadeIn` to alerts and other late elements. Do not add per-component keyframes or new timings. `app.module.ts` turns animations off when the OS asks for reduced motion.
- Icons are `bp:*` SVGs registered in `core/icons`. New menu entries use an icon name from `admin-icons.ts`.
- Visual check without an admin login: serve locally with a temporary fake `setAuthState` in `AuthManagerService.initializeAuthentication`, check 1280px and 390px in DevTools, then restore the file before finishing.

### Done when

- [ ] Correct SPA and tenant
- [ ] Feature lives in the reserved folder
- [ ] Material and CSS follow the shared modules and theme
- [ ] Visual work matches the shared design system and, where relevant, the Stitch auth or dashboard references
- [ ] `ng build` succeeds for the touched SPA

## User web

User web is the reader and creator site for the `user` tenant. It is a Next.js app, not an SPA. Decisions, folder layout, and phases are in `docs/user-web-implementation-plan.md`. Read that file first.

### Before coding

1. Read `docs/user-web-implementation-plan.md` and the matching feature in the build plan roadmap.
2. Read the current `src/app` route group, the feature folder under `src/features/<feature>`, `src/lib/gateway`, `src/lib/auth`, and `src/store`.
3. Read [Design system](#design-system) before any visual change. Page design needs the matching Stitch desktop and mobile screens. If they have not been shared, build only the data and route wiring with a plain `bp-page` placeholder, and say so.
4. Confirm the Gateway route and permission in the build plan contract. Do not invent routes or permissions.

### Server or client

- Default to a Server Component. Fetch data there through `src/lib/gateway`.
- Add `'use client'` only for state, effects, or browser events. Keep client components small and push them to the leaves.
- Files that touch the session, secrets, or the Gateway client import `server-only`.
- Pass plain serializable props from server to client. Never pass a token.

### Data and writes

| Need | Use |
|---|---|
| Public read on a page | Cached fetcher with `'use cache'`, `cacheLife`, `cacheTag('post:{slug}')` etc. |
| Signed-in read on a page | Uncached fetcher with the session bearer, inside `<Suspense>` |
| Form write that changes a server-rendered page | Server Action: Zod validation, Gateway call, then `updateTag` or `revalidateTag` |
| Instant toggle or client-only data (like, bookmark, mark read, suggestions) | RTK Query endpoint on `/api/v1`, optimistic update with `onQueryStarted` |

- Map Gateway's error envelope `{ traceId, code, message, details }` to field errors for forms. Show `traceId` only in a support detail, never raw stack text.
- Forward or create `X-Correlation-Id` on every Gateway call. The Gateway client already does this; do not call `fetch` to Gateway elsewhere.

### Auth

- The Next.js server is the confidential client `blogopedia-user-web`. The client is registered in the Identity console with [Identity config](../blogopedia-platform/SKILL.md#identity-config); its secret lives only in `deploy/.env` or a local env file.
- `src/proxy.ts` checks only that a session exists for `(account)` and `(studio)`. Route group layouts check permissions with `requirePermission`. Client components hide actions with `selectHasPermission`. Gateway and services still enforce.
- Login, register, forgot, and reset pages are Identity Server pages. Link to `/auth/login` or the Identity Server register URL.
- Never log tokens, codes, or the session id.

### Redux

- One store per request from `makeStore`, created in `StoreProvider`. Preload the session summary from the root layout.
- Feature slices in `src/features/<feature>/state`. Endpoints join `gatewayApi` with `injectEndpoints`.
- Typed hooks from `src/store/hooks.ts`. Memoized selectors with `createSelector`.
- No tokens, secrets, or data that only a Server Component renders.

### SEO

- Every public page exports `generateMetadata` built with `src/lib/seo` helpers: title, description, canonical, Open Graph, Twitter card.
- Posts emit `BlogPosting` JSON-LD, authors `Person`, listings `BreadcrumbList`.
- New public URL patterns join `sitemap.ts`. Private areas stay disallowed in `robots.ts`.
- Missing or unpublished content calls `notFound()`.
- Use `next/image` with explicit `sizes` and `next/font`. No layout shift from late content.
- Once released, public URL paths are a contract (`.cursor/rules/01-core.mdc`). Change them only with redirects and the user's agreement.

### Styling

- Design-system entry is imported once in `src/styles/globals.scss`. Use `bp-*` classes and `--bp-*` tokens.
- Component styles are `*.module.scss` next to the component and use tokens only. No hex, no raw pixel spacing outside tokens.
- Radix UI Primitives give accessible behavior. Style them with `bp-*` classes and CSS Modules.
- Icons are `bp:*` 1.5px stroke SVG components in `src/components/icons`.
- No Tailwind, CSS-in-JS runtime, Angular Material, or themed component library. Do not copy Tailwind or Leafline branding from Stitch HTML; recreate the layout with `bp-*` classes.
- Respect `prefers-reduced-motion`. Motion uses CSS transitions on design-system timings only.

### Security

- User Markdown renders only through `src/lib/markdown` (sanitized). No `dangerouslySetInnerHTML` with user content.
- Keep the CSP nonce from `src/proxy.ts` on inline scripts such as JSON-LD.
- Route handlers that mutate check `Origin` and the session. Return relative-only redirects.

### Done when

- [ ] Code sits in the reserved folder (`app` route group, `features/<feature>`, `components`, `lib`, `store`)
- [ ] No token or secret reaches client code, Redux, or `NEXT_PUBLIC_` variables
- [ ] Public pages have metadata, and new public URLs are in the sitemap
- [ ] Styling uses the design system only, and designed screens match the Stitch desktop and mobile references at 1280px and 390px
- [ ] `npm run lint`, `npm run typecheck`, `npm test`, and `npm run build` pass in `src/webapps/user-web`
- [ ] Changed pages checked in the browser, including signed-out, signed-in, empty, and error states
- [ ] The user-web tracker and the roadmap feature are updated

## Design system

### Source of truth

- Tokens and framework: `src/webapps/design-system/styles`
- Host CSS export: `src/webapps/design-system/styles/blogopedia.css`
- Global SPA entry: each Angular SPA `src/styles.scss`
- SPA-only density: `src/assets/styles/_app.scss`
- User web entry: `src/webapps/user-web/src/styles/globals.scss`, imported once in the root layout. Component styles are CSS Modules beside each component
- Identity Server entry: `wwwroot/css/blogopedia.css` plus `wwwroot/css/site.css`
- Images: `src/assets/images`
- Auth portal screens: `screens/` HTML from Stitch project `10102410297112134564`. Details: [auth-portal.md](auth-portal.md)
- Admin dashboard and shell screens: `screens/dashboard-desktop` and `screens/dashboard-mobile` from the same project. Details: [admin-dashboard.md](admin-dashboard.md)
- User web home and article screens: `screens/blogopedia-home-*` and `screens/blogopedia-article-*` from the same project. Details: [user-web-blog.md](user-web-blog.md)

Read those files before adding UI styles. For login, register, forgot password, or reset password, read the matching desktop and mobile Stitch screens first. For the Admin SPA shell, dashboard, or a new admin screen, read [admin-dashboard.md](admin-dashboard.md) and both dashboard screens first. For User web public pages, read [user-web-blog.md](user-web-blog.md) and the home and article screens first.

### How to style a screen

1. SPA controls use Angular Material through the shared modules. Identity Server Razor pages use `bp-button`, `bp-field`, and `bp-input`.
2. Use framework classes for page, grid, card, badge, nav, and spacing: `bp-page`, `bp-row`, `bp-col-*`, `bp-card`, `bp-badge`, `bp-nav`, `mt-*`.
3. Use CSS variables from the theme: `--bp-color-*`, `--bp-space-*`, `--bp-font-*`.
4. Keep feature CSS local and small. Do not restyle Material or Bootstrap from a local palette.
5. Match the Stitch auth screens for header, editorial split, form card, field anatomy, alerts, and mobile stacking. Recreate that layout with `bp-*` classes. Do not copy Tailwind or Leafline branding into the product.

### Theme rules

- One green Blogopedia theme for Admin SPA, Gateway SPA, User web, and Identity Server pages.
- Admin may be denser. User may be roomier. Identity Server uses the same colors and type. None of them invent a second palette.
- Stitch color names (`ink`, `paper`, `accent`, `nav`, and the semantic set) map onto the existing `--bp-color-*` tokens.
- Keep token names. Change token values only in `_variables.scss`, `_theme.scss`, and `blogopedia.css` together.
- Keep quoted font family names in `--bp-font-sans` and `--bp-font-serif`. Use `meta.inspect()` when emitting those Sass lists into CSS custom properties.
- After a token change, copy `blogopedia.css` to Identity Server `wwwroot/css/blogopedia.css`.
- Add a global class only if multiple screens need it.
- Do not hardcode hex values in feature files.
- Current shipped type is Titillium Web for titles and body. Load weights 400, 600, and 700. The Stitch screens use STIX Two Text and Instrument Sans. Keep Titillium Web until a later coordinated token update is requested.

### User web rules

- User web is React, so Angular Material is not available. Controls are plain elements with `bp-button`, `bp-field`, `bp-input`, `bp-field-error`, `bp-alert`, `bp-badge`, and `bp-card`. Radix UI Primitives provide dialog, menu, popover, tabs, and toast behavior, styled with those classes.
- Component CSS Modules reference `--bp-color-*`, `--bp-space-*`, `--bp-font-*`, and `--bp-radius-*` only. Promote a style to the design system when a second Blogopedia UI needs it.
- Titillium Web loads through `next/font` and feeds `--bp-font-sans`. Do not add a second font.
- User web may be roomier than Admin SPA. It never adds a second palette.
- Build each page from its Stitch desktop and mobile screens once they are shared. Until then, routes render plain `bp-page` placeholders.
- Home, category, tag, search, author, and article pages follow the home and article screens. Reuse `PageIntro`, `PillNav`, `PostCard`, `PostGrid`, `FeaturedPostCard`, and `chips.module.scss` before writing a new card or pill.

### Auth portal rules

- Identity Server owns login, register, forgot password, and reset password. SPAs redirect there.
- User tenant may show register. Admin tenant has no public self-registration.
- Desktop auth: nav header, two-column editorial split, form card on the right.
- Mobile auth: compact nav header, stacked emblem and heading, full-width form card, 24px page margins.
- Form cards use `surface`, a 1px `line` border, labeled 44px fields, and a full-width primary action.
- Identity Server input errors render under the related field with `bp-field-error`. Do not put field validation in the old summary banner.
- Identity Server forms keep the same HTML post and use `wwwroot/js/auth-portal.js` with jQuery AJAX so validation can finish without a full page refresh. Posts still send the antiforgery token.
- After a 2FA code is issued, Resend code stays disabled for 60 seconds. The countdown is page convenience; the server still rejects an earlier resend.
- Success and informational messages may still use `bp-alert`. Field mistakes stay under the input.
- Use inline SVG marks with a 1.5px stroke. Keep sentence-case headings and plain action labels.

### Admin dashboard rules

- Admin screens sit inside the shared shell: `nav` sidebar (rail on desktop, drop-down drawer on phones) and the top bar. Do not build a second shell per feature.
- Every routed admin screen starts with `<div class="admin-page">` and `<admin-page-header>`. Put page buttons in `[page-actions]`.
- Dashboard cards and panels are hairline: `surface`, `line` border, `--bp-radius-md`, no shadow. Reuse `admin-metric-card`, `admin-section-panel`, `admin-bar-chart`, and `admin-empty-state` before writing a new card.
- Status color comes from tone tokens (`accent`, `warn`, `info` and their `-soft` pair), never from a local palette.
- Admin icons are `bp:*` stroke SVGs from `core/icons/admin-icons.ts`. Register new icons there.
- Material buttons get 8px corners and the accent fill from the Admin `_theme.scss` overrides. Do not reshape buttons in component CSS.

### Done when

- [ ] No new one-off color or spacing system
- [ ] Admin SPA, Gateway SPA, and User web still import the same design-system entry
- [ ] Identity Server still loads the shared host stylesheet
- [ ] Material overrides stay in SPA `_theme.scss` and `design-system/styles/_material.scss`
- [ ] Auth or form screens match the corresponding Stitch desktop and mobile references
- [ ] Admin shell and dashboard screens match `screens/dashboard-desktop` and `screens/dashboard-mobile` at 1280px and 390px
- [ ] User web public pages match `screens/blogopedia-home-*` and `screens/blogopedia-article-*` at 1280px and 390px
