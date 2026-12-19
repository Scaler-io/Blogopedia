---
name: blogopedia-design-system
description: Applies the shared Blogopedia green theme and minimal CSS framework across Admin SPA, Gateway SPA, User web (Next.js), and Identity Server pages. Use when creating or changing UI, layout, CSS, SCSS, CSS Modules, Angular Material styling, assets, visual components, the Admin SPA shell and dashboard, User web pages, or Identity Server login, register, forgot-password, and reset-password screens.
---

# Blogopedia design system

## Source of truth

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

## How to style a screen

1. SPA controls use Angular Material through the shared modules. Identity Server Razor pages use `bp-button`, `bp-field`, and `bp-input`.
2. Use framework classes for page, grid, card, badge, nav, and spacing: `bp-page`, `bp-row`, `bp-col-*`, `bp-card`, `bp-badge`, `bp-nav`, `mt-*`.
3. Use CSS variables from the theme: `--bp-color-*`, `--bp-space-*`, `--bp-font-*`.
4. Keep feature CSS local and small. Do not restyle Material or Bootstrap from a local palette.
5. Match the Stitch auth screens for header, editorial split, form card, field anatomy, alerts, and mobile stacking. Recreate that layout with `bp-*` classes. Do not copy Tailwind or Leafline branding into the product.

## Theme rules

- One green Blogopedia theme for Admin SPA, Gateway SPA, User web, and Identity Server pages.
- Admin may be denser. User may be roomier. Identity Server uses the same colors and type. None of them invent a second palette.
- Stitch color names (`ink`, `paper`, `accent`, `nav`, and the semantic set) map onto the existing `--bp-color-*` tokens.
- Keep token names. Change token values only in `_variables.scss`, `_theme.scss`, and `blogopedia.css` together.
- Keep quoted font family names in `--bp-font-sans` and `--bp-font-serif`. Use `meta.inspect()` when emitting those Sass lists into CSS custom properties.
- After a token change, copy `blogopedia.css` to Identity Server `wwwroot/css/blogopedia.css`.
- Add a global class only if multiple screens need it.
- Do not hardcode hex values in feature files.
- Current shipped type is Titillium Web for titles and body. Load weights 400, 600, and 700. The Stitch screens use STIX Two Text and Instrument Sans. Keep Titillium Web until a later coordinated token update is requested.

## User web rules

- User web is React, so Angular Material is not available. Controls are plain elements with `bp-button`, `bp-field`, `bp-input`, `bp-field-error`, `bp-alert`, `bp-badge`, and `bp-card`. Radix UI Primitives provide dialog, menu, popover, tabs, and toast behavior, styled with those classes.
- Component CSS Modules reference `--bp-color-*`, `--bp-space-*`, `--bp-font-*`, and `--bp-radius-*` only. Promote a style to the design system when a second Blogopedia UI needs it.
- Titillium Web loads through `next/font` and feeds `--bp-font-sans`. Do not add a second font.
- User web may be roomier than Admin SPA. It never adds a second palette.
- Build each page from its Stitch desktop and mobile screens once they are shared. Until then, routes render plain `bp-page` placeholders.
- Home, category, tag, search, author, and article pages follow the home and article screens. Reuse `PageIntro`, `PillNav`, `PostCard`, `PostGrid`, `FeaturedPostCard`, and `chips.module.scss` before writing a new card or pill.

## Auth portal rules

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

## Admin dashboard rules

- Admin screens sit inside the shared shell: `nav` sidebar (rail on desktop, drop-down drawer on phones) and the top bar. Do not build a second shell per feature.
- Every routed admin screen starts with `<div class="admin-page">` and `<admin-page-header>`. Put page buttons in `[page-actions]`.
- Dashboard cards and panels are hairline: `surface`, `line` border, `--bp-radius-md`, no shadow. Reuse `admin-metric-card`, `admin-section-panel`, `admin-bar-chart`, and `admin-empty-state` before writing a new card.
- Status color comes from tone tokens (`accent`, `warn`, `info` and their `-soft` pair), never from a local palette.
- Admin icons are `bp:*` stroke SVGs from `core/icons/admin-icons.ts`. Register new icons there.
- Material buttons get 8px corners and the accent fill from the Admin `_theme.scss` overrides. Do not reshape buttons in component CSS.

## Done when

- [ ] No new one-off color or spacing system
- [ ] Admin SPA, Gateway SPA, and User web still import the same design-system entry
- [ ] Identity Server still loads the shared host stylesheet
- [ ] Material overrides stay in SPA `_theme.scss` and `design-system/styles/_material.scss`
- [ ] Auth or form screens match the corresponding Stitch desktop and mobile references
- [ ] Admin shell and dashboard screens match `screens/dashboard-desktop` and `screens/dashboard-mobile` at 1280px and 390px
- [ ] User web public pages match `screens/blogopedia-home-*` and `screens/blogopedia-article-*` at 1280px and 390px
