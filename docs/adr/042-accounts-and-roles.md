# ADR-042: Accounts and roles: everyone signs in

- **Status:** Accepted (the scope; the mechanism is decided in the implementation PR and recorded here)
- **Date:** 2026-11-23 (Sprint 5)
- **README:** §15 D42 · §3 · §8.5 · §12 Sprint 5
- **Supersedes:** [ADR-010](010-student-identity-without-authentication.md)

## Context

Since Sprint 0 authentication was out of scope (§3) to protect the deadline: a student was a `studentId` in the request, kept per browser in `localStorage` (D10), and the manager and staff endpoints were open. The Sprint 5 UI overhaul plans the app's pages for what comes next (proper student, manager, counter and admin areas), and M1 brought accounts into scope so that those areas are real and the open endpoints are closed.

## Decision

- **Everyone signs in.** Four roles: **student**, **canteen manager** (today's "publisher"), **counter staff** and **administrator**.
- **Only students create their own account** (register). Every other account is seeded; the administrator manages staff accounts and roles.
- **Separate sign-in pages by role where that makes sense**, and a role may ask for more than a password: the administrator does.
- **The API enforces roles:** a student acts only on their own orders; menu, dish, forecast and report routes need the manager; `MarkPickedUp` and `MarkNoShow` need counter staff (or the manager); account management needs the administrator. The `studentId` in requests is replaced by the signed-in student.
- **Decided in the implementation PR, then recorded here:** the token or cookie mechanism, password hashing, the administrator's extra sign-in data, whether manager and counter staff share a sign-in page, the new routes and error codes (README §7), and the schema change (a migration M1 creates).

## Consequences

- §3 no longer lists authentication as out of scope; risk 7 is updated.
- The frontend's per-browser student id (`StudentIdentity`) goes away; every order belongs to an account.
- Backend work in Sprint 5 grows: accounts, roles on every route, tests, Postman requests for every new error code.
- Seeded staff accounts are **SYNTHETIC** and their passwords are for development only.
