# ADR-062: A limit on wrong sign-ins

- **Status:** Accepted
- **Date:** 2026-12-07 (Sprint 7, item 10)
- **README:** §15 D62 · §12 Sprint 7 (item 10); amends D42 (the sign-in) · later §5 (R30), §7, §8.5 and §11 in the item's PR

## Context

Route 21 (`SignIn`) answers a wrong email or password with `Account.InvalidCredentials` (401), and a wrong administrator code with `Account.CodeRequired` (401), as often as it is called. The emailed codes already stop after 5 wrong tries (R24, R25), but a password can be guessed without end, the administrator's included (its TOTP code is a second factor, not a limit). Claude raised it on 7 Dec 2026 while proposing the items added to Sprint 7; M1 took it with Claude's recommendation.

## Decision

Chosen by M1 on 7 Dec 2026 (all as recommended):

- **Planned rule R30: 5 wrong sign-ins for one email within 15 minutes lock that email's sign-in** until the oldest of those 5 is 15 minutes old. While it is locked, every sign-in for that email is refused, **the right password too** (otherwise the lock tells a guesser when the password is right). A wrong password, an unknown email and a wrong or missing administrator code all count, so the answer is the same whether or not the email has an account. A successful sign-in clears the email's count.
- **A second count per client address:** 50 wrong sign-ins from one address within 15 minutes lock that address the same way, against one place trying many emails. *(M1 accepted a .NET rate limiter per address; Claude made it count wrong sign-ins only, as the email's count does, because a limiter on every request would refuse the end-to-end tests and Newman, which sign in hundreds of times a minute from `localhost`.)*
- **The answer:** 429 `Account.TooManySignIns`, its `detail` saying in how many minutes to try again, and a `Retry-After` header with the seconds. The UI words it by code in the three languages (as `Account.CodeWrong` on the reset page) and, on the student sign-in page, points to *Forgot your password?*. A student's reset (R25) does not unlock the sign-in: the lock simply ends.
- **Kept in memory** (`ISignInThrottle` over `TimeProvider`), no table and no migration: an API restart clears every count. The API runs as one instance (a hosted deployment is out), so one memory is enough. The numbers are canteen settings (`Canteen:SignInFailuresPerEmail` 5, `SignInFailuresPerAddress` 50, `SignInLockMinutes` 15), checked at start like the others.

## Consequences

- A password can be tried at most 5 times per 15 minutes per email; the administrator's account is covered the same way.
- Someone who knows a student's email can keep that student's sign-in locked by failing on purpose; the student's open sessions are not touched (the cookie is not a sign-in), and the lock ends 15 minutes after the attempts stop. Accepted for a campus canteen; a CAPTCHA or an emailed unlock would be the next step, not taken.
- Tests: the throttle as a unit (the 5th, the 6th, a success clearing, the window sliding, the address count) on a fake clock; route 21 integration tests for 429, `Retry-After`, the right password refused while locked and accepted after; the settings' checks. **Postman and the end-to-end tests must never fail a sign-in 5 times on a seeded account** within 15 minutes (two Newman runs on one database): their wrong-password requests use the per-run accounts they make.
- Not done: a lock stored in the database, a lock that survives a restart, an unlock email, CAPTCHA.
