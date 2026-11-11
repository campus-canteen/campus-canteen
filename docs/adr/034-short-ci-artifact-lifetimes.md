# ADR-034: CI artifacts and logs are kept briefly

- **Status:** Accepted
- **Date:** 2026-11-10 (Sprint 4)
- **README:** §15 D34 · §13 (CI pipeline)

## Context

A private repository has limited storage for Actions artifacts. Every CI run uploads a coverage report, the frontend job can upload Playwright reports, and the default retention was 90 days, so storage would fill.

## Decision

- `coverage-report`: kept 7 days.
- `playwright-report`: uploaded only when the frontend job fails, kept 5 days.
- Every other artifact and all run logs: 14 days (the repository's retention setting, lowered from 90).

The 17 older artifacts were deleted when this was set.

## Consequences

- Expired artifacts are deleted by GitHub, so space frees itself.
- A failure older than two weeks can no longer be inspected from CI; re-run the job to get a fresh report.
