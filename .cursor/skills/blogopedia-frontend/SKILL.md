---
name: blogopedia-frontend
description: Implements consistent Blogopedia Angular 22 NgModule SPA work. Use when adding or changing Admin SPA or Gateway SPA screens, routes, modules, guards, Material usage, assets, frontend services, or when SPA chrome must stay aligned with the shared green auth portal design.
---

# Blogopedia frontend

This skill covers the Angular apps: Admin SPA and Gateway SPA. User web is a Next.js app; use `.cursor/skills/blogopedia-user-web/SKILL.md` for it, and do not add Angular code to the old `user-spa` scaffold.

## Before coding

1. Decide the app: Admin SPA or Gateway SPA (both `admin` tenant).
2. Read the current feature folder, `AppMaterialModule`, `SharedModule`, and `src/styles.scss`.
3. Confirm the screen talks to Gateway, never to a domain service directly.
4. Read `blogopedia-design-system` before any visual change. For auth-adjacent or form-heavy UI, also read [auth-portal.md](../blogopedia-design-system/auth-portal.md) and the matching files under `screens/`. For Admin SPA shell, dashboard, or new admin screens, read [admin-dashboard.md](../blogopedia-design-system/admin-dashboard.md) and `screens/dashboard-desktop|mobile`.

## Layout to follow

Mirror Ecoeden-style structure:

- `src/app/core` for auth, guards, interceptors, API clients
- `src/app/shared` for reusable UI and `SharedModule`
- `src/app/features/<feature>` for screens
- `src/app/layout` for shell chrome
- `src/assets/images` for images
- `src/assets/styles` for SPA density only

## Implementation rules

- Keep NgModule components (`standalone: false`).
- Import Material only through `AppMaterialModule` / `SharedModule`.
- Use the shared design system for look and spacing.
- Admin SPA, Gateway SPA, and User web may differ in density and navigation. They share theme tokens.
- Unauthenticated visits redirect to Identity Server. Do not rebuild login, forgot password, or reset password inside either SPA.
- SPA and mobile OIDC clients, redirect URIs, post-logout URIs, CORS origins, and scopes are configured in the Identity console through the Chrome DevTools MCP with `.cursor/skills/blogopedia-identity-config/SKILL.md`. Do not change `IdentityCatalog` or Identity Server appsettings to add a new SPA port or callback. The SPA environment only holds the authority URL, `client_id`, and scopes; never a secret.
- SPA headers, cards, fields, alerts, and empty states follow the same green editorial language as the Stitch auth screens: `paper` canvas, `surface` cards, hairline `line` borders, `nav` header, accent actions, sentence-case copy.
- Keep Blogopedia product names. Do not ship Leafline branding or Tailwind from the Stitch HTML.
- Build the touched SPA after the change.

## Admin SPA structure

The Admin SPA follows the Blogsphere management web app layout. Add new screens the same way:

- `core/model` for view models, `core/constants/navigation.constants.ts` as the single menu and placeholder-route source, `core/auth` for OIDC and permissions, `core/guards` for functional guards and `AdminRouteData`.
- `core/services/interface/<name>-service.interface.ts` declares the service and its `InjectionToken`. `core/services/mock/` holds dummy data until the Gateway API exists. The feature module provides the token, so swapping mock for real is one provider line.
- `state/<slice>/<slice>.action|reducer|selector|effect.ts` with NgRx creators (`createAction`, `createReducer`, `createSelector`, `createEffect`). Root slices go in `store/app.state.ts`; feature slices use `StoreModule.forFeature` in the feature module.
- Components are OnPush and zoneless: `input()`, `output()`, `computed`, `store.selectSignal`. Each shared component has its own NgModule re-exported by `SharedModule`.
- Routed screens read `title`, `description`, and `icon` from route `data` and render `<admin-page-header>` inside `<div class="admin-page">`.
- Motion uses Angular animations from `shared/animations/admin.animations.ts` (`pageTransition`, `staggerIn`, `fadeIn`, `expandCollapse`). The shell already fades each route in. For a screen's content, add `animations: [staggerIn]`, bind `[@staggerIn]="<list length>"` on the container, and give the children a `reveal` class. Add `@fadeIn` to alerts and other late elements. Do not add per-component keyframes or new timings. `app.module.ts` turns animations off when the OS asks for reduced motion.
- Icons are `bp:*` SVGs registered in `core/icons`. New menu entries use an icon name from `admin-icons.ts`.
- Visual check without an admin login: serve locally with a temporary fake `setAuthState` in `AuthManagerService.initializeAuthentication`, check 1280px and 390px in DevTools, then restore the file before finishing.

## Done when

- [ ] Correct SPA and tenant
- [ ] Feature lives in the reserved folder
- [ ] Material and CSS follow the shared modules and theme
- [ ] Visual work matches the shared design system and, where relevant, the Stitch auth or dashboard references
- [ ] `ng build` succeeds for the touched SPA
