---
name: blogopedia-design-system
description: Applies the shared Blogopedia green theme and minimal CSS framework across Admin SPA, User SPA, and Identity Server pages. Use when creating or changing UI, layout, CSS, SCSS, Angular Material styling, assets, or visual components.
---

# Blogopedia design system

## Source of truth

- Tokens and framework: `src/webapps/design-system/styles`
- Host CSS export: `src/webapps/design-system/styles/blogopedia.css`
- Global SPA entry: each SPA `src/styles.scss`
- SPA-only density: `src/assets/styles/_app.scss`
- Identity Server entry: `wwwroot/css/blogopedia.css` plus `wwwroot/css/site.css`
- Images: `src/assets/images`

Read those files before adding UI styles.

## How to style a screen

1. SPA controls use Angular Material through the shared modules. Identity Server Razor pages use `bp-button`, `bp-field`, and `bp-input`.
2. Use framework classes for page, grid, card, badge, nav, and spacing: `bp-page`, `bp-row`, `bp-col-*`, `bp-card`, `bp-badge`, `bp-nav`, `mt-*`.
3. Use CSS variables from the theme: `--bp-color-*`, `--bp-space-*`, `--bp-font-*`.
4. Keep feature CSS local and small. Do not restyle Material or Bootstrap from a local palette.

## Theme rules

- One green Blogopedia theme for both SPAs and Identity Server pages.
- Admin may be denser. User may be roomier. Identity Server uses the same colors and type. None of them invent a second palette.
- Keep token names. Change token values only in `_variables.scss`, `_theme.scss`, and `blogopedia.css` together.
- Keep quoted font family names in `--bp-font-sans` and `--bp-font-serif`. Use `meta.inspect()` when emitting those Sass lists into CSS custom properties.
- After a token change, copy `blogopedia.css` to Identity Server `wwwroot/css/blogopedia.css`.
- Add a global class only if multiple screens need it.
- Do not hardcode hex values in feature files.

## Done when

- [ ] No new one-off color or spacing system
- [ ] Both SPAs still import the same design-system entry
- [ ] Identity Server still loads the shared host stylesheet
- [ ] Material overrides stay in SPA `_theme.scss` and `design-system/styles/_material.scss`
