# ADR-030: The desktop frontend is part of the project

- **Status:** Accepted; its "desktop only" and "no authentication" parts are replaced by [ADR-043](043-the-ui-design-the-serving-line.md) and [ADR-042](042-accounts-and-roles.md) (Sprint 5)
- **Date:** 2026-11-10 (Sprint 4)
- **README:** §15 D30 · §3 · §8.5

## Context

A UI was out of scope (§3) until a teammate built an Angular frontend (#45). Left outside the plan, it would have no tests, no CI and no rules, and could drift from the API.

## Decision

The frontend in `frontend/` is in scope from Sprint 4. It is a client of the `/api/v1` routes only and adds **no business rule**: the API decides, and the UI shows the API's answers and refusals. Desktop browsers only (1080p and wider), no authentication (a student id per browser, [ADR-010](010-student-identity-without-authentication.md)). It is built and tested in CI like the API.

## Consequences

- A student workspace (menus, cart, pickup window, my orders, cancel) and a publisher workspace (dishes, publish a menu, the daily report); README §8.5 lists the slices each one calls.
- Two skills cover it, `angular-frontend` and `frontend-testing`; a second CI job builds it and runs its specs and end-to-end tests.
- A mobile layout stays out of scope.
