---
name: blogopedia-user-web
description: Implements Blogopedia User web work in the Next.js App Router app at src/webapps/user-web, with server rendering for SEO, a server-side OIDC session, Redux Toolkit and RTK Query, and the shared green design system. Use when adding or changing User web pages, routes, layouts, metadata, sitemap, Server Components, Server Actions, route handlers, Redux slices, RTK Query endpoints, auth or session code, or when replacing the old Angular user-spa scaffold.
---

# Blogopedia User web

User web is the reader and creator site for the `user` tenant. It is a Next.js app, not an SPA. Decisions, folder layout, and phases are in `docs/user-web-implementation-plan.md`. Read that file first.

## Before coding

1. Read `docs/user-web-implementation-plan.md` and the matching feature in the build plan roadmap.
2. Read the current `src/app` route group, the feature folder under `src/features/<feature>`, `src/lib/gateway`, `src/lib/auth`, and `src/store`.
3. Read `blogopedia-design-system` before any visual change. Page design needs the matching Stitch desktop and mobile screens. If they have not been shared, build only the data and route wiring with a plain `bp-page` placeholder, and say so.
4. Confirm the Gateway route and permission in the build plan contract. Do not invent routes or permissions.

## Server or client

- Default to a Server Component. Fetch data there through `src/lib/gateway`.
- Add `'use client'` only for state, effects, or browser events. Keep client components small and push them to the leaves.
- Files that touch the session, secrets, or the Gateway client import `server-only`.
- Pass plain serializable props from server to client. Never pass a token.

## Data and writes

| Need | Use |
|---|---|
| Public read on a page | Cached fetcher with `'use cache'`, `cacheLife`, `cacheTag('post:{slug}')` etc. |
| Signed-in read on a page | Uncached fetcher with the session bearer, inside `<Suspense>` |
| Form write that changes a server-rendered page | Server Action: Zod validation, Gateway call, then `updateTag` or `revalidateTag` |
| Instant toggle or client-only data (like, bookmark, mark read, suggestions) | RTK Query endpoint on `/api/v1`, optimistic update with `onQueryStarted` |

- Map Gateway's error envelope `{ traceId, code, message, details }` to field errors for forms. Show `traceId` only in a support detail, never raw stack text.
- Forward or create `X-Correlation-Id` on every Gateway call. The Gateway client already does this; do not call `fetch` to Gateway elsewhere.

## Auth

- The Next.js server is the confidential client `blogopedia-user-web`. The client is registered in the Identity console with `blogopedia-identity-config`; its secret lives only in `deploy/.env` or a local env file.
- `src/proxy.ts` checks only that a session exists for `(account)` and `(studio)`. Route group layouts check permissions with `requirePermission`. Client components hide actions with `selectHasPermission`. Gateway and services still enforce.
- Login, register, forgot, and reset pages are Identity Server pages. Link to `/auth/login` or the Identity Server register URL.
- Never log tokens, codes, or the session id.

## Redux

- One store per request from `makeStore`, created in `StoreProvider`. Preload the session summary from the root layout.
- Feature slices in `src/features/<feature>/state`. Endpoints join `gatewayApi` with `injectEndpoints`.
- Typed hooks from `src/store/hooks.ts`. Memoized selectors with `createSelector`.
- No tokens, secrets, or data that only a Server Component renders.

## SEO

- Every public page exports `generateMetadata` built with `src/lib/seo` helpers: title, description, canonical, Open Graph, Twitter card.
- Posts emit `BlogPosting` JSON-LD, authors `Person`, listings `BreadcrumbList`.
- New public URL patterns join `sitemap.ts`. Private areas stay disallowed in `robots.ts`.
- Missing or unpublished content calls `notFound()`.
- Use `next/image` with explicit `sizes` and `next/font`. No layout shift from late content.
- Once released, public URL paths are a contract (`01-no-breaking-changes`). Change them only with redirects and the user's agreement.

## Styling

- Design-system entry is imported once in `src/styles/globals.scss`. Use `bp-*` classes and `--bp-*` tokens.
- Component styles are `*.module.scss` next to the component and use tokens only. No hex, no raw pixel spacing outside tokens.
- Radix UI Primitives give accessible behavior. Style them with `bp-*` classes and CSS Modules.
- Icons are `bp:*` 1.5px stroke SVG components in `src/components/icons`.
- No Tailwind, CSS-in-JS runtime, Angular Material, or themed component library. Do not copy Tailwind or Leafline branding from Stitch HTML; recreate the layout with `bp-*` classes.
- Respect `prefers-reduced-motion`. Motion uses CSS transitions on design-system timings only.

## Security

- User Markdown renders only through `src/lib/markdown` (sanitized). No `dangerouslySetInnerHTML` with user content.
- Keep the CSP nonce from `src/proxy.ts` on inline scripts such as JSON-LD.
- Route handlers that mutate check `Origin` and the session. Return relative-only redirects.

## Done when

- [ ] Code sits in the reserved folder (`app` route group, `features/<feature>`, `components`, `lib`, `store`)
- [ ] No token or secret reaches client code, Redux, or `NEXT_PUBLIC_` variables
- [ ] Public pages have metadata, and new public URLs are in the sitemap
- [ ] Styling uses the design system only, and designed screens match the Stitch desktop and mobile references at 1280px and 390px
- [ ] `npm run lint`, `npm run typecheck`, `npm test`, and `npm run build` pass in `src/webapps/user-web`
- [ ] Changed pages checked in the browser, including signed-out, signed-in, empty, and error states
- [ ] The user-web tracker and the roadmap feature are updated
