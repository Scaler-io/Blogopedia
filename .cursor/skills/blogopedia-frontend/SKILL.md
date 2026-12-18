---
name: blogopedia-frontend
description: Implements consistent Blogopedia Angular 22 NgModule SPA work. Use when adding or changing Admin SPA or User SPA screens, routes, modules, guards, Material usage, assets, frontend services, or when SPA chrome must stay aligned with the shared green auth portal design.
---

# Blogopedia frontend

## Before coding

1. Decide the app: Admin SPA (`admin` tenant) or User SPA (`user` tenant).
2. Read the current feature folder, `AppMaterialModule`, `SharedModule`, and `src/styles.scss`.
3. Confirm the screen talks to Gateway, never to a domain service directly.
4. Read `blogopedia-design-system` before any visual change. For auth-adjacent or form-heavy UI, also read [auth-portal.md](../blogopedia-design-system/auth-portal.md) and the matching files under `screens/`.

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
- Admin and User may differ in density and navigation. They share theme tokens.
- Unauthenticated visits redirect to Identity Server. Do not rebuild login, register, forgot password, or reset password inside either SPA.
- SPA and mobile OIDC clients, redirect URIs, post-logout URIs, CORS origins, and scopes are configured in the Identity console through the Chrome DevTools MCP with `.cursor/skills/blogopedia-identity-config/SKILL.md`. Do not change `IdentityCatalog` or Identity Server appsettings to add a new SPA port or callback. The SPA environment only holds the authority URL, `client_id`, and scopes; never a secret.
- SPA headers, cards, fields, alerts, and empty states follow the same green editorial language as the Stitch auth screens: `paper` canvas, `surface` cards, hairline `line` borders, `nav` header, accent actions, sentence-case copy.
- Keep Blogopedia product names. Do not ship Leafline branding or Tailwind from the Stitch HTML.
- Build the touched SPA after the change.

## Done when

- [ ] Correct SPA and tenant
- [ ] Feature lives in the reserved folder
- [ ] Material and CSS follow the shared modules and theme
- [ ] Visual work matches the shared design system and, where relevant, the Stitch auth references
- [ ] `ng build` succeeds for the touched SPA
