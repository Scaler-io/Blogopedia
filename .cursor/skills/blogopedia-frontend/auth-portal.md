# Auth portal visual reference

Stitch project: **Green Minimalist Auth Portal** (`10102410297112134564`).
Design system on that canvas: **Leafline — Design System**.

Read the matching desktop and mobile HTML before changing Identity Server auth pages or any form-heavy screen that should feel like the same product.

## Screen files

| Screen | File |
| --- | --- |
| Login — Desktop | `screens/login-desktop/LoginDesktop.html` |
| Login — Mobile | `screens/login-mobile/LoginMobile.html` |
| Register — Desktop | `screens/register-desktop/RegisterDesktop.html` |
| Register — Mobile | `screens/register-mobile/RegisterMobile.html` |
| Forgot Password — Desktop | `screens/forgot-password-desktop/ForgotPasswordDesktop.html` |
| Forgot Password — Mobile | `screens/forgot-password-mobile/ForgotPasswordMobile.html` |
| Reset Password — Desktop | `screens/reset-password-desktop/ResetPasswordDesktop.html` |
| Reset Password — Mobile | `screens/reset-password-mobile/ResetPasswordMobile.html` |

Refresh a screen with Stitch MCP `get_screen` + `download_file`, or:

```bash
npx @google/stitch download screen <screen-id> --project 10102410297112134564 --html --output <file>
```

## Product mapping

Stitch copy uses the Leafline brand. Blogopedia keeps Blogopedia names, tenants, and routes.

- User tenant pages: login, register, forgot password, reset password
- Admin tenant pages: login, 2FA, and account recovery as the plan defines. Admin has no public self-registration, even though the Stitch set includes Register screens
- Keep existing Identity Server field names, return URLs, and tenant routes

## Layout

Desktop (1280×1024 reference):

- Full-height `paper` page
- `nav` header, 64px, brand mark + wordmark on the left, one contextual action on the right
- Centered `max-w-5xl` two-column split: editorial column left, form card right
- Editorial column: 80px accent-soft emblem, display heading, muted supporting sentence
- Form card: `surface`, 1px `line` border, 12px corners, 32px padding, max width ~28rem (`max-w-md`)

Mobile (390×884 reference):

- Same `nav` header, 56px, brand left, one text action right
- 24px page margins
- Stack: 48px emblem, mobile display heading, supporting sentence, then the form card
- Card padding 24px. No two-column split

## Components to match

- Header: deep green bar, light ink, leaf mark in `accent-soft`
- Primary button: full width of the card, 44px min height, `accent` fill, `on-accent`/`nav-ink` label
- Secondary header action: outlined light border on the nav bar
- Text fields: 44px min height, visible label, optional 16px leading icon, muted placeholder
- Password fields: reveal toggle with an accessible Show/Hide label
- Helper text under password on register; checklist on reset
- Field errors sit directly under the related input. Do not collect input mistakes in a form banner
- Alerts: info on forgot password (30-minute link), success after send/update. Keep warn tokens for the field error text
- Card footer: muted prompt on the left, accent text action on the right
- Icons and emblems: inline SVG, 1.5px stroke, `currentColor`

## Token mapping

Stitch color names map onto existing Blogopedia tokens:

| Stitch | Blogopedia |
| --- | --- |
| `ink`, `ink-muted`, `paper`, `surface`, `line` | `--bp-color-ink`, `--bp-color-ink-muted`, `--bp-color-paper`, `--bp-color-surface`, `--bp-color-line` |
| `accent`, `accent-strong`, `accent-soft` | `--bp-color-accent`, `--bp-color-accent-strong`, `--bp-color-accent-soft` |
| `nav`, `nav-ink` | `--bp-color-nav`, `--bp-color-nav-ink` |
| `success` / `warn` / `info` and `-soft` | matching `--bp-color-*` tokens |

Spacing in the screens follows 4 / 8 / 16 / 24 / 32 / 48px, which already matches `--bp-space-*`.

## Implementation constraints

- Recreate the layout with Blogopedia `bp-*` classes and tokens. Do not paste Tailwind, the Stitch CDN script, or Leafline strings into the apps
- Current shipped font is Titillium Web for titles and body, including Identity Server auth pages. Stitch screens use STIX Two Text and Instrument Sans, 8px button corners, and hairline cards without drop shadows. Keep shipped token names. Change font, radius, or shadow values only in `_variables.scss`, `_theme.scss`, and `blogopedia.css` together, and only when the user asks for that token update
- Voice: sentence case, warm and plain. Example actions from the screens: Sign in, Create account, Send reset link, Update password
