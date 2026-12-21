# ADR-078: Stored sessions and an audit log

- **Status:** Accepted (built: the sessions in item 5's first part, #218; the audit log in its second part)
- **Date:** 2026-12-20 (Sprint 9)
- **README:** §15 D78 · §5 R44, R45 · §6 UC-44, UC-45 · §7 routes 64–68 · §9.2 · §12 Sprint 9 item 5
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

**Audit log (R45, item 5's second part).** Staff actions are written as rows of their own, in a new table `AuditEntries`, in the same save as the action: the dishes (create, edit including the price, deactivate or reactivate, delete), the menus (publish, edit, delete), the staff accounts (create, role or active, password reset), the students (deactivate, reactivate), and the wallets' top-ups and payouts. Not the counter's pickups and no-shows, which the orders already record.

- **What an entry holds:** its id (v7), when (UTC), who (the signed-in staff account's id, which every command now carries as `ByAccountId`), the action, what it was done to (an id), and only that action's values: a dish's price, a price change's old and new price, a staff account's role and active state, a top-up's or payout's amount. A dish's name and a menu's date are **copied** as the entry's label, so a later rename or delete does not change what the log says; an account is kept **by id only**, its name and email read when the log is shown, so a deleted student (R37) reads as *a deleted account* and the log holds no personal data of its own.
- **Written by the action's handler**, through `AuditTrail`, just before its one save: a refused request records nothing, and an action that loses a race leaves no entry. A change that changes nothing a person would see (a staff account saved with the same role and state, a student set to the state it has) records nothing.
- **Kept for good:** no route changes or deletes an entry, and the table has no foreign key, so deleting an account, a dish or a menu keeps its entries.
- **Read by the administrator** (routes 67 and 68, `/admin/audit`): a period of canteen-local days, at most 366, newest first, 50 a page (`Canteen:AuditLogPageSize`), or the whole period as a CSV in D51's format. The page words every action as a whole sentence in its language from the action and its values; the API sends no text.

## Consequences

- Every signed-in request reads one more row by primary key, and writes one at most once an hour per session.
- A session ended elsewhere answers 401 at its next request, and the UI's interceptor opens the sign-in page with *Your sign-in has ended*, as for an expired cookie.
- Signing out one device no longer needs a password change; *Sign out everywhere* is one tap, and also signs out this device, so the person signs in again where they are.
- Two migrations, one per part (`AddSessions`, then `AddAuditLog`: the `AuditEntries` table with an index on `AtUtc`), made by M5 without asking M1 first (only M1 makes migrations, D23); M1 reviewed them on 21 Dec, found them sound and kept them with M5.
- Twelve handlers take the acting account and write one more row in their save; nothing else they do changes. `DeleteMenuItem` now reads the dish before deleting it, for its name.
- The log grows for good: a row per staff action is small, and a canteen's staff act a few hundred times a week, so it needs no cleaning in the project's lifetime.
- Rejected for the audit log: writing it outside the action's save (an entry for an action that then failed, or an action with no entry), the email copied into the entry (personal data kept after R37's deletion), and text in the entry (it would be in one language).
- Rejected: keeping sessions only in memory (lost at every restart, and the list would differ between instances once the API is hosted, D75); storing the client address (personal data the list does not need).
