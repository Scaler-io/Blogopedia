# Admin dashboard visual reference

Stitch project: **Green Minimalist Auth Portal** (`10102410297112134564`).

Read both files before changing the Admin SPA shell (sidebar, top bar), the dashboard, or any new admin screen. New admin screens reuse this chrome and these primitives.

## Screen files

| Screen | Stitch ID | File |
| --- | --- | --- |
| Dashboard — Desktop | `node_1433533577831272468` | `screens/dashboard-desktop/DashboardDesktop.html` |
| Dashboard — Mobile | `node_14876904542290327404` | `screens/dashboard-mobile/DashboardMobile.html` |

Refresh with Stitch MCP `get_screen` (`projects/10102410297112134564/screens/<id>`) + `download_file`, or `npx @google/stitch download screen <id> --project 10102410297112134564 --html --output <file>`.

## Where it lives in the Admin SPA

| Part | Owner |
| --- | --- |
| Sidebar, profile card, nav links, groups, sign out | `src/app/layout/sidebar/**` |
| Top bar (desktop surface bar, mobile green bar) | `src/app/layout/topbar` |
| Page title row with icon tile, subtitle, `[page-actions]` | `src/app/shared/components/page-header` |
| KPI card with tone (`accent` / `warn` / `info`) | `src/app/shared/components/metric-card` |
| Hairline panel with header row and `[panel-actions]` | `src/app/shared/components/section-panel` |
| SVG column chart | `src/app/shared/components/bar-chart` |
| Empty placeholder | `src/app/shared/components/empty-state` |
| Page stack, page padding, content width | `.admin-page`, `--bp-page-pad`, `--bp-page-gap` in `src/assets/styles/_app.scss` |
| Stroke icons | `src/app/core/icons/admin-icons.ts`, used as `<mat-icon svgIcon="bp:name" />` |
| 8px Material buttons, accent fill | `mat.button-overrides` / `mat.icon-button-overrides` in `src/assets/styles/_theme.scss` |

## Layout

Desktop (≥576px, 1280 reference):

- Sidebar 16rem, `nav` background. Collapses to a 4.5rem icon rail from the top bar menu button.
- Brand row 64px with an `accent-strong` bottom border, 32px `accent-soft` leaf mark, wordmark.
- Profile card: `accent-strong` border, `accent-strong` 40% fill, 40px `accent` avatar, name, role pills (`accent-soft` fill, `ink` text).
- Nav rows 40px, 8px corners, `accent-soft` icons. Active row: solid `accent`, `nav-ink` label. Groups show a chevron and indent children.
- Sign out sits in a footer with an `accent-strong` top border and `accent-soft` text.
- Top bar 64px, `surface`, `line` bottom border, 32px side padding: menu button, muted "Editorial overview · date", notifications with an `accent` dot, help, 36px avatar menu (Account center, Sign out).
- Content: `paper` canvas, 32px padding, max width `$bp-content-width` (72rem), 32px gap between sections.
- Title row: 40px `accent-soft` icon tile with `line` border, 28px title, muted subtitle, primary action on the right.
- KPI grid: 2 columns, 4 at ≥992px, 16px gap.
- Lower grid at ≥992px: 2fr main panel (pending review list) and 1fr side column (weekly chart, moderation queue).

Mobile (<576px, 390 reference):

- Top bar becomes the 56px `nav` bar: menu, brand, notifications, avatar. Help and the date line hide.
- The sidebar becomes a drop-down drawer under that bar (profile card + links + sign out), with a dimmed backdrop. No side rail.
- 24px page padding and section gap. Title row hides the icon tile; the primary action uses a short label ("New").
- KPI grid stays 2×2 with 8px gap, 16px card padding, smaller value. Hints hide; the delta pill stays.
- Panels stack. List rows wrap the action under the meta line.

## Components to match

- Cards and panels: `surface`, 1px `line` border, `--bp-radius-md` (12px), **no shadow**. Panels have a header row separated by a `line` border.
- KPI tile and delta pill share the tone: `accent` → `accent-soft` tile + `success-soft` pill, `warn` → `warn-soft`, `info` → `info-soft`.
- List rows: `line` dividers, semibold title, muted meta with a `bp-badge` category pill, outlined `mat-stroked-button` action.
- Moderation items: `paper` fill, `line` border, `--bp-radius-sm`, handle plus a `warn` reason.
- Chart: `accent-soft` bars, peak bars in `accent`, `line` baseline, muted day labels.
- Buttons: Material `mat-flat-button` (primary) and `mat-stroked-button` (secondary) with `--bp-radius-sm` corners from the theme overrides. Do not restyle them per component.
- Icons: inline SVG, 1.5px stroke, `currentColor`, registered once under the `bp` namespace. Add new icons to `admin-icons.ts`; do not use the Material Icons font ligatures.

## Token mapping

Colors follow [auth-portal.md](auth-portal.md#token-mapping). `on-accent` maps to `--bp-color-nav-ink`.

Type and shape map to the nearest shipped tokens. Do not add tokens for these:

| Stitch | Blogopedia |
| --- | --- |
| `display-lg` 40px (KPI value) | `--bp-font-2xl` desktop, `--bp-font-xl` mobile |
| `headline-lg` 32px (page title) | `--bp-font-xl` |
| `headline-sm` 20px (panel title, wordmark) | `--bp-font-lg` |
| `title-md` / `body-md` 16px | `--bp-font-md` |
| `body-sm` / `label-lg` 13–14px | `--bp-font-sm` |
| `label-sm` / `mono-sm` 12px | `--bp-font-xs` (use `tabular-nums` for numbers) |
| `rounded` 8px | `--bp-radius-sm` |
| `rounded-md` 12px | `--bp-radius-md` |

Keep Titillium Web. Do not load STIX Two Text, Instrument Sans, or a mono font for the dashboard.
