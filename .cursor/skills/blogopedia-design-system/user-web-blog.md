# User web blog visual reference

Stitch project: **Green Minimalist Auth Portal** (`10102410297112134564`).

Read the matching desktop and mobile files before changing the User web header, footer, home feed, archive pages, post cards, or the article page. New public pages reuse this chrome and these primitives.

## Screen files

| Screen | Stitch ID | File |
| --- | --- | --- |
| Blogopedia Home — Desktop | `node_220019041506609049` | `screens/blogopedia-home-desktop/BlogopediaHomeDesktop.html` |
| Blogopedia Home — Mobile | `node_6644094404795153478` | `screens/blogopedia-home-mobile/BlogopediaHomeMobile.html` |
| Blogopedia Article — Desktop | `node_1904218811023519373` | `screens/blogopedia-article-desktop/BlogopediaArticleDesktop.html` |
| Blogopedia Article — Mobile | `node_14783265789135962269` | `screens/blogopedia-article-mobile/BlogopediaArticleMobile.html` |

Refresh with Stitch MCP `get_screen` (`projects/10102410297112134564/screens/<id>`) + `download_file` (`projects/10102410297112134564/files/<id>`), or `npx @google/stitch download screen <id> --project 10102410297112134564 --html --output <file>`.

## Where it lives in User web

| Part | Owner |
| --- | --- |
| Header: brand, primary nav with active underline, Register and Sign in, menu drawer | `src/components/layout/site-header.tsx`, `primary-nav.tsx`, `mobile-nav-drawer.tsx` |
| Article mobile context header (back link, category pill, Sign in) | `SiteHeader` `mobileContext` prop, set by `src/app/(public)/posts/[slug]/layout.tsx` |
| Footer: brand column plus Categories and Reader & Studio columns | `src/components/layout/site-footer.tsx` |
| Kicker, title, lead, bottom rule | `src/components/layout/page-intro.tsx` |
| Page and section rhythm | `src/components/layout/feed-page.module.scss` |
| Topic and tag pills | `src/components/ui/pill-nav.tsx`, items from `features/posts/topic-nav.ts` |
| Category pill, Featured pill, tag chips, muted meta | `src/components/ui/chips.module.scss` |
| Post card and 2-column grid | `src/components/ui/post-card.tsx`, `post-grid.tsx` |
| Featured essay card (7/5 split with cover) | `src/components/ui/featured-post-card.tsx` |
| Cover diagram drawn from tags with tokens | `src/components/ui/post-cover-figure.tsx` |
| Pagination | `src/components/ui/pagination.tsx` |
| Article reading sheet | `src/app/(public)/posts/[slug]/page.tsx` |

Each route group layout renders `SiteHeader` and `<main>`. The root layout renders only the shell and footer. Listing pages live in `(public)/(browse)`. Route groups do not change URLs.

## Layout

Desktop (≥992px header, ≥768px content, 1280 reference):

- Header 64px, `nav` background, `accent-strong` bottom border. Brand, then Home, each category, Search, Studio. The active link is `nav-ink`, semibold, with a 2px `accent-soft` underline. Register is outlined, Sign in is solid `accent`.
- Content width 72rem with 24px side margins, 32px page padding and section gap.
- Home: intro (kicker, 36px title, lead, pills) above a `line` rule; "Featured essay" card; "Latest published posts" heading with a "Search archive" link; 2-column card grid; pagination with "Page n of m (x posts)" on the left.
- Article: 48px top padding, one 48rem `surface` reading sheet with 32px padding. Top row has the category pill and date on the left and "All articles" on the right. Header shows title, lead, "Written by Name · headline", and reading time over a `line` rule. Then the cover figure, the body at 65ch, tag chips with a tag icon, and comments.

Mobile (390 reference):

- Header 56px: brand, outlined Sign in, solid Register, and an icon-only menu button that opens the drawer. The design has no menu button. It stays so phone users can reach Studio, bookmarks, and notifications.
- Article header swaps the brand for "‹ All articles", the category pill, and a text Sign in.
- Pills scroll sideways and bleed to the screen edge. The featured card is text-only with two tags. Cards hide the summary and show "By author · #first tag".
- Article top row shows date and reading time. The byline stacks name over headline between two `line` rules. The cover uses the compact diagram.

## Components to match

- Cards: `surface`, 1px `line` border, `--bp-radius-md`, no shadow. Post cards turn the border `accent` on hover.
- Category pill: `accent-soft` fill, `accent` text, pill radius. Featured pill: `success-soft` and `success`.
- Tag chips: `paper` with a `line` border on the featured card; `accent-soft` and `accent` on the article.
- Buttons in the header and pagination use `--bp-radius-sm`, 12px semibold labels.
- Cover figure: `paper` panel with `line` border. Nodes go `surface`/`line`, `accent-soft`/`accent`, then `nav`/`nav-ink`, joined by `accent` arrows. Labels are the post's first three tags. Replace it with the Media Service cover image when posts carry one (F04, F11).
- Comments empty state: `paper` panel, `accent` comment icon (in an `accent-soft` tile on desktop), "No comments yet" heading.

## Token mapping

Colors follow [auth-portal.md](auth-portal.md#token-mapping). `on-accent` maps to `--bp-color-surface`.

| Stitch | Blogopedia |
| --- | --- |
| `display-lg` 40px (page and article title) | `--bp-font-2xl` desktop, `--bp-font-xl` mobile |
| `headline-lg` 32px (featured title) | `--bp-font-xl` desktop, `--bp-font-lg` mobile |
| `headline-sm` 20px (section, card title, wordmark) | `--bp-font-lg` |
| `body-lg` 16px (article body, desktop lead) | `--bp-font-md` |
| `body-md` / `body-sm` 13–14px | `--bp-font-sm` |
| `label-sm` / `mono-sm` 12px (pills, tags, buttons, kicker) | `--bp-font-xs` |
| `gutter-sm` / `md` / `lg` / `xl` / `section` | `--bp-space-2` / `4` / `5` / `6` / `7` |
| `rounded` 8px | `--bp-radius-sm` |
| `rounded-md` 12px | `--bp-radius-md` |

Keep Titillium Web. Do not load STIX Two Text, Instrument Sans, or Source Code Pro; mono labels use Titillium at `--bp-font-xs`.
