# ADR-010: Student identity without authentication

- **Status:** Superseded by [ADR-042](042-accounts-and-roles.md) (Sprint 5)
- **Date:** 2026-10-15 (Sprint 0)
- **README:** §15 D10 · §3 (out of scope) · §8.5

## Context

Authentication is out of scope (§3), but orders belong to a student, and R11 needs to know who is ordering.

## Decision

The student is identified by a `studentId` (a `Guid`) in the request body or route. The manager and staff endpoints are not protected. The frontend keeps a random `studentId` per browser in `localStorage` (`StudentIdentity`, [ADR-030](030-the-frontend-is-in-scope.md)).

## Consequences

- Anyone who knows a student id can act as that student: a documented limitation, not a bug.
- Two people testing on two browsers are two students, so R11 does not get in their way.
