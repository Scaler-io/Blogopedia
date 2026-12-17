---
name: blogopedia-backend
description: Implements consistent Blogopedia .NET backend work in the single solution. Use when adding or changing APIs, workers, Gateway, Identity Server, shared libraries, contracts, persistence, or backend tests.
---

# Blogopedia backend

## Before coding

1. Read `Docs/blogopedia-build-plan.md` for the owning service, route family, store, and auth rule.
2. Open `src/backend/Blogopedia.Backend.sln` context and the target project files.
3. Confirm the change belongs to one owner: Identity Server, Gateway, a domain service, a worker, or `shared`.

## Implementation rules

- Keep Api / Application / Domain / Infrastructure boundaries.
- Put shared envelopes, paging, and cross-service contracts in `Blogopedia.Contracts`.
- Put logging and host setup in `Blogopedia.Observability` and `Blogopedia.Hosting`.
- Do not share entities or databases across services.
- Public routes stay under the plan's `/api/v1/...` Gateway paths.
- Internal routes stay off YARP and require machine tokens.
- Add or update tests in the owning `*.Tests` project.

## Done when

- [ ] Change matches the plan and existing layer layout
- [ ] Contracts remain compatible, or the user approved a break
- [ ] `dotnet build src/backend/Blogopedia.Backend.sln` succeeds
- [ ] Touched tests run
