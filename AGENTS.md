# Blogopedia agent guide

Read `Docs/blogopedia-build-plan.md` before changing architecture, contracts, auth, or stores.

## Layout

- Backend: one solution at `src/backend/Blogopedia.Backend.sln`
- Shared .NET libraries: `src/backend/shared`
- SPAs: `src/webapps/admin-spa` and `src/webapps/user-spa`
- Shared frontend theme: `src/webapps/design-system`
- Do not add Angular apps to the .NET solution

## Always follow

- `.cursor/rules/` guardrails
- `.cursor/skills/` workflows for backend, frontend, design, change safety, verification, compose, and CI/CD

## Ownership

- Each service owns its store and models
- Browser and mobile clients call Gateway only
- Admin SPA uses the admin tenant. User SPA uses the user tenant
- Both SPAs share one visual theme from the design system
