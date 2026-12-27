# Blogopedia CI reference

Blogsphere IdentityService uses this shape: `pipeline.yml` calls reusable `build.yml`, `code-analysis.yml`, then on `main` push `github-release.yml` and `docker-build-push.yml`. Blogopedia keeps that split and adds tests plus container validation because this repo has many hosts. Releases use semver tags from root `VERSION`, not `v1.0.<run_number>`.

## pipeline.yml

```yaml
name: pipeline

on:
  push:
    branches:
      - main
      - develop
      - "feature/**"
      - "release/**"
      - "hotfix/**"
  pull_request:
    branches:
      - develop
      - main
    types:
      - opened
      - synchronize
      - reopened
      - ready_for_review
  workflow_dispatch:

concurrency:
  group: pipeline-${{ github.ref }}
  cancel-in-progress: true

permissions:
  contents: read

jobs:
  build:
    name: Build
    permissions:
      contents: read
      actions: write
    uses: ./.github/workflows/build.yml

  test:
    name: Test
    needs: [build]
    permissions:
      contents: read
      actions: write
    uses: ./.github/workflows/test.yml

  code_analysis:
    name: Code Analysis
    needs: [build]
    permissions:
      contents: read
      actions: write
    uses: ./.github/workflows/code-analysis.yml

  container_validate:
    name: Container Validate
    needs: [build]
    permissions:
      contents: read
    uses: ./.github/workflows/container-validate.yml

  ci_gate:
    name: CI Gate
    if: always()
    needs: [test, code_analysis, container_validate]
    runs-on: ubuntu-latest
    steps:
      - name: Confirm CI jobs succeeded
        env:
          NEEDS_JSON: ${{ toJSON(needs) }}
        run: |
          echo "$NEEDS_JSON"
          echo "$NEEDS_JSON" | jq -e 'all(.[]; .result == "success")'

  github_release:
    name: GitHub Release
    needs: [ci_gate]
    if: ${{ github.ref == 'refs/heads/main' && github.event_name == 'push' }}
    permissions:
      contents: write
    uses: ./.github/workflows/github-release.yml

  docker_build_push:
    name: Docker Build & Push
    needs: [github_release]
    if: ${{ github.ref == 'refs/heads/main' && github.event_name == 'push' && needs.github_release.outputs.should_release == 'true' }}
    uses: ./.github/workflows/docker-build-push.yml
    with:
      registry: ${{ vars.DOCKER_REGISTRY || 'docker.io' }}
      namespace: ${{ vars.DOCKERHUB_NAMESPACE }}
      tag: ${{ needs.github_release.outputs.release_tag }}
    secrets:
      DOCKER_USERNAME: ${{ secrets.DOCKER_USERNAME }}
      DOCKER_PASSWORD: ${{ secrets.DOCKER_PASSWORD }}
```

## build.yml

Reusable. Check out, `actions/setup-dotnet` from `global.json`, restore and build `src/backend/Blogopedia.Backend.sln` in `Release`, `actions/setup-node` 24, `npm ci` and `ng build` for Admin SPA and Gateway SPA, `npm ci` and `npm run build` for User web (`src/webapps/user-web`). Upload SPA `dist` and User web `.next/standalone` artifacts with 14-day retention.

## test.yml

Reusable. Start a Postgres 16 service. Create databases from `deploy/postgres/init/01-create-databases.sql` and `gateway_tests_db`. Set `POSTGRES_HOST`, `POSTGRES_PORT`, `POSTGRES_USER`, and `POSTGRES_PASSWORD`. Always:

- `dotnet test src/backend/Blogopedia.Backend.sln --configuration Release --filter "Category!=E2E"`. Tests marked `Category=E2E` need the compose stack and run only in a job that starts it
- `npm ci` and `npm test -- --watch=false` in `src/webapps/admin-spa`
- same for `src/webapps/gateway-spa`
- `npm ci`, `npm run lint`, `npm run typecheck`, and `npm test` in `src/webapps/user-web` (Vitest, no watch). Playwright runs only in the compose E2E job

Publish TRX or JUnit reports as artifacts. A failed test fails the job.

## code-analysis.yml

Reusable, after build:

- `dotnet list package --vulnerable --include-transitive` for the backend solution
- `dotnet format --verify-no-changes` when the format tool is available; otherwise analyzer build with `RunAnalyzersDuringBuild=true`
- `dotnet list package --outdated` as informational
- `npm audit --omit=dev` or equivalent for each SPA, fail on high/critical if the command supports it
- write `code-analysis-report.csv` and upload `CodeAnalysisReport`

Fail on build errors. Treat vulnerable packages as a failed check unless the user has accepted a documented exception.

## container-validate.yml

Reusable:

```bash
cp deploy/.env.example deploy/.env
docker compose -f deploy/docker-compose.yml config
docker buildx build --file <dockerfile> --tag blogopedia-validate:<name> <context>
```

Build every image in the matrix. Do not log in to Docker Hub. Do not push.

## github-release.yml

```yaml
name: github-release

on:
  workflow_call:
    outputs:
      release_tag:
        description: Release tag created by the workflow
        value: ${{ jobs.release.outputs.release_tag }}
      should_release:
        description: Whether a new tag was created
        value: ${{ jobs.release.outputs.should_release }}

jobs:
  release:
    runs-on: ubuntu-latest
    permissions:
      contents: write
    outputs:
      release_tag: ${{ steps.tag.outputs.release_tag }}
      should_release: ${{ steps.tag.outputs.should_release }}
    steps:
      - uses: actions/checkout@v4
        with:
          fetch-depth: 0
      - id: tag
        run: |
          VERSION="$(tr -d '[:space:]' < VERSION)"
          RELEASE_TAG="v${VERSION}"
          echo "release_tag=$RELEASE_TAG" >> "$GITHUB_OUTPUT"
          if git ls-remote --exit-code --tags origin "refs/tags/${RELEASE_TAG}" >/dev/null 2>&1; then
            echo "should_release=false" >> "$GITHUB_OUTPUT"
          else
            echo "should_release=true" >> "$GITHUB_OUTPUT"
          fi
      - uses: softprops/action-gh-release@v2
        if: ${{ steps.tag.outputs.should_release == 'true' }}
        with:
          tag_name: ${{ steps.tag.outputs.release_tag }}
          name: Release ${{ steps.tag.outputs.release_tag }}
          target_commitish: ${{ github.sha }}
          generate_release_notes: true
```

## docker-build-push.yml

Reusable. Inputs: `registry`, `namespace`, `tag`. Secrets: `DOCKER_USERNAME`, `DOCKER_PASSWORD`.

Use a matrix over the image list in `SKILL.md`. For each row:

- `docker/setup-buildx-action@v3`
- `docker/login-action@v3`
- `docker/build-push-action@v6` with `push: true`
- tags: `${{ inputs.registry }}/${{ inputs.namespace }}/${{ matrix.image }}:${{ inputs.tag }}` and `latest`

.NET context `src/backend`. SPA context `src/webapps`. Mailtrap Local context `deploy/mailtrap-local`. Dockerfile path is the host Dockerfile from compose.

## Secrets and vars

| Name | Where | Purpose |
|------|--------|---------|
| `DOCKER_USERNAME` | secret | Docker Hub login |
| `DOCKER_PASSWORD` | secret | Docker Hub token |
| `DOCKER_REGISTRY` | var | default `docker.io` |
| `DOCKERHUB_NAMESPACE` | var | Docker Hub user or org |

Do not commit those values. `GITHUB_TOKEN` is enough to create the release.
