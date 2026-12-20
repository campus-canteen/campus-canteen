# ADR-078: Stored sessions and an audit log

- **Status:** Accepted (the sessions, built in item 5's first part; the audit log follows in its second part)
- **Date:** 2026-12-20 (Sprint 9)
- **README:** §15 D78 · §5 R44 · §6 UC-44 · §7 routes 64–66 · §9.2 · §12 Sprint 9 item 5
- **Amends:** [ADR-042](042-accounts-and-roles.md) (the sign-in cookie now names a stored session)

## Context

Sprint 9 item 5 asks for staff security: a list of an account's open sessions with *Sign out everywhere* for every role, and an audit log of staff actions that the administrator reads and exports.

Until now a sign-in was only a cookie (D42): encrypted, 14 days with sliding expiration, holding the account's id, role and, since D58, its security stamp. Nothing on the server knew a sign-in existed, so there was nothing to list and nothing to end one at a time. The only way to end sessions was a new security stamp (R26), which ends **every** session of the account at once, and only as a side effect of a password change.

## Decision

**Sessions (R44).** Every sign-in stores a row in a new table `AccountSessions`: its id (v7), the account, the device, when it signed in and when it was last active. The cookie carries the session's id beside what it held before.

- **Checked on every request:** `SessionCheck`, which already read the account (R18, R26), also reads the session by its id. A session that is gone, belongs to another account, or was last active **14 days** ago or more ends the request's sign-in (401). A cookie with no session id (issued before this decision) is signed out once.
- **Last active** is written at most **once an hour** per session, straight to the row (`ExecuteUpdate`, outside the unit of work), so a busy page does not write on every request.
- **The device** is read from the sign-in's `User-Agent` as *browser · system* (*Edge · Windows*, *Safari · iPhone*), or nothing; no address and no full header is stored. The UI names a session with no device *Unknown device*.
- **Ending sessions:** signing out removes this session; an account removes any of its other sessions (route 65) or all of them, this one included (*Sign out everywhere*, route 66). A password change keeps only the session that changed it; a password reset, the administrator's new staff password, a deactivation and a change of role remove them all. The security stamp stays as it was (D58): the stored session is what a person sees and ends, the stamp still ends what a stolen or older cookie holds.
- **Cleaning:** each sign-in removes the account's sessions idle for 14 days; deleting the account removes them by the database's cascade. The data export (D68) holds them.

**Audit log (item 5's second part, to be built).** Staff actions are written as rows of their own in the same save as the action: the dishes (create, edit including the price, deactivate or reactivate, delete), the menus (publish, edit, delete), the staff accounts (create, role or active, password reset), the students (deactivate, reactivate), and the wallets' top-ups and payouts. Not the counter's pickups and no-shows, which the orders already record. The administrator reads the log and exports it. Its rule, routes and table come with that part.

## Consequences

- Every signed-in request reads one more row by primary key, and writes one at most once an hour per session.
- A session ended elsewhere answers 401 at its next request, and the UI's interceptor opens the sign-in page with *Your sign-in has ended*, as for an expired cookie.
- Signing out one device no longer needs a password change; *Sign out everywhere* is one tap, and also signs out this device, so the person signs in again where they are.
- Two migrations, one per part (`AddSessions`, then the audit log's), made by M5 with M1's agreement.
- Rejected: keeping sessions only in memory (lost at every restart, and the list would differ between instances once the API is hosted, D75); storing the client address (personal data the list does not need).
