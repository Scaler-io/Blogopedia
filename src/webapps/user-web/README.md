# Blogopedia User web

Next.js 16 App Router application for Blogopedia readers and authors (`src/webapps/user-web`), using React 19, Server Components, Cache Components, Redux Toolkit + RTK Query, and the shared Blogopedia green design system (`src/webapps/design-system`).

## Scripts

```bash
npm run dev          # Start local Turbopack dev server on http://localhost:4201
npm run build        # Create standalone production build
npm run start        # Run production server on http://localhost:4201
npm run lint         # Run ESLint flat config
npm run typecheck    # Generate Next route types and run tsc --noEmit
npm test             # Run Vitest unit and component tests
npm run test:e2e     # Run Playwright smoke tests (desktop 1280px and mobile 390px)
```
