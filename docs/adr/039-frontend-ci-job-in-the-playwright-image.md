# ADR-039: The frontend CI job runs in the Playwright image

- **Status:** Accepted
- **Date:** 2026-11-11 (Sprint 4)
- **README:** §15 D39 · §13 (CI pipeline)

## Context

The frontend job installed its browser with `npx playwright install --with-deps chromium`. `--with-deps` installs about ten system packages (fonts, X libraries) from Ubuntu's mirrors on every run. On 11 Nov 2026 the runners could not resolve those mirrors (`Temporary failure resolving 'archive.ubuntu.com'`); apt waited about 20 s per package, and the job failed after 11 minutes, on the first run of #56 and again on its re-run. GitHub reported no incident. The API job, which installs nothing from apt, passed both times. A browser install that depends on a third party's mirrors can fail any PR for reasons unrelated to it.

## Decision

The job runs inside Microsoft's Playwright image, `mcr.microsoft.com/playwright:v1.64.1-resolute` (Ubuntu 26.04, like the runner), with `--ipc=host` as Playwright recommends for Chromium. The image already holds Chromium and every library it needs, so the install step is gone. The image tag always equals `@playwright/test` in `frontend/package.json`, so the browser is the build that version expects; the two are bumped in the same PR.

## Consequences

- No step of the frontend job uses Ubuntu's mirrors; the image comes from Microsoft's registry, and .NET and Node from their usual downloads.
- Pulling the image adds a short fixed cost to each run, instead of a variable apt install.
- A Playwright upgrade has one more line to change (`frontend-testing` skill says so).
- Locally nothing changes: `npx playwright install chromium` once, or `E2E_CHANNEL=chrome` / `msedge` (README §17).
