---
name: blogopedia-frontend
description: Implements consistent Blogopedia Angular 22 NgModule SPA work. Use when adding or changing Admin SPA or User SPA screens, routes, modules, guards, Material usage, assets, or frontend services.
---

# Blogopedia frontend

## Before coding

1. Decide the app: Admin SPA (`admin` tenant) or User SPA (`user` tenant).
2. Read the current feature folder, `AppMaterialModule`, `SharedModule`, and `src/styles.scss`.
3. Confirm the screen talks to Gateway, never to a domain service directly.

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
- Build the touched SPA after the change.

## Done when

- [ ] Correct SPA and tenant
- [ ] Feature lives in the reserved folder
- [ ] Material and CSS follow the shared modules and theme
- [ ] `ng build` succeeds for the touched SPA
