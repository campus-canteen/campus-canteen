# ADR-033: Vitest, zoneless and OnPush: Angular's current defaults

- **Status:** Accepted (amends [ADR-032](032-angular-22.md))
- **Date:** 2026-11-10 (Sprint 4)
- **README:** §15 D33 · §11 (frontend tests)

## Context

After the upgrade to Angular 22, the specs still ran on Karma, which Angular 22 calls legacy: they needed Chrome on every laptop and in CI, and `npm ci` printed deprecation warnings. The app kept the old behaviour the migrations had pinned.

## Decision

Specs run on **Vitest** (Angular's `unit-test` builder) on jsdom, with no browser. The app uses Angular 22's defaults: **zoneless** (no `zone.js`), **OnPush** components and the `fetch` HTTP backend.

## Consequences

- 67 specs in about 5 s, no Chrome needed; `npm ci` prints no deprecation warning.
- Under zoneless and OnPush, everything a template reads must be a signal, or it is never re-rendered; the publisher page's form values became signals.
- Specs call `detectChanges()` after every action, so they cannot prove the real app re-renders by itself; the end-to-end tests do.
