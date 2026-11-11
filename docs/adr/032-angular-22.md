# ADR-032: Angular 22, upgraded one major version at a time

- **Status:** Accepted, amended by [ADR-033](033-vitest-and-angular-defaults.md) (the runner and the defaults)
- **Date:** 2026-11-10 (Sprint 4)
- **README:** §15 D32

## Context

The frontend arrived on Angular 19, which was out of support, and `npm audit` reported 45 vulnerabilities (2 critical, 16 high).

## Decision

Upgrade to Angular **22** with `ng update`, one major version at a time (19 → 20 → 21 → 22), with the build, the specs and the end-to-end tests green after each step. Keep the app's behaviour through the upgrade (the migrations pinned zone-based change detection, `Eager` components and the XHR backend), and turn **strict template checking on**: the migration's own config (`strictTemplates: false` with suppressed diagnostics) did not build. Move Playwright to 1.64.1.

## Consequences

- `npm audit` reports 0 vulnerabilities; every template binding is type-checked at build time.
- The pinned behaviour was replaced by Angular's current defaults in [ADR-033](033-vitest-and-angular-defaults.md).
- Later upgrades follow the same path (`angular-frontend` skill): one major at a time, reading every migration's diff.
