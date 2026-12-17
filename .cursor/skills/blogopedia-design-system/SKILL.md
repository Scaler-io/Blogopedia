---
name: blogopedia-design-system
description: Applies the shared Blogopedia theme and minimal CSS framework across Admin SPA and User SPA. Use when creating or changing UI, layout, CSS, SCSS, Angular Material styling, assets, or visual components.
---

# Blogopedia design system

## Source of truth

- Tokens and framework: `src/webapps/design-system/styles`
- Global entry: each SPA `src/styles.scss`
- SPA-only density: `src/assets/styles/_app.scss`
- Images: `src/assets/images`

Read those files before adding UI styles.

## How to style a screen

1. Use Angular Material for controls: buttons, fields, tables, dialogs, menus, toolbars.
2. Use framework classes for page, grid, card, badge, and spacing: `bp-page`, `bp-row`, `bp-col-*`, `bp-card`, `bp-badge`, `mt-*`.
3. Use CSS variables from the theme: `--bp-color-*`, `--bp-space-*`, `--bp-font-*`.
4. Keep feature SCSS local and small. Do not restyle Material from scratch.

## Theme rules

- One Blogopedia theme for both SPAs.
- Admin may be denser. User may be roomier. Neither invents a second palette.
- Add a global class only if multiple screens need it.
- Do not hardcode hex values in feature files.

## Done when

- [ ] No new one-off color or spacing system
- [ ] Both SPAs still import the same design-system entry
- [ ] Material overrides stay in `design-system/styles/_material.scss`
