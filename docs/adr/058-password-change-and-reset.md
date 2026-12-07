# ADR-058: Passwords changed by their owner, reset by email or by the administrator

- **Status:** Accepted
- **Date:** 2026-12-03 (Sprint 7, item 2)
- **README:** §15 D58 · §3 · §12 Sprint 7 (item 2); amends D53 (the code is no longer the only email) and D42 / R18 (when a session ends) · later §5, §6, §7, §8.5 and §11 in the item's PRs
- **Amended by:** [ADR-063](063-an-email-confirming-a-placed-order.md) (a third email, confirming a placed order)

## Context

Since D42 a password is set once: a student's at sign-up (since D53, through the emailed code), a staff member's by the administrator, the administrator's from configuration. Nobody can change their own, a student who forgets theirs has no way back in, and the administrator can only deactivate a staff account, not give it a new password. README §12's backlog held "account self-service" for a later sprint, and M1 took it into Sprint 7 on 2 Dec 2026. Since D56 the API sends email through Gmail's API, so a reset code can reach a student the same way the sign-up code does.

## Decision

Chosen by M1 on 2 Dec 2026 (R24's rules for the reset code, every session elsewhere ended, every role changes its own password), with the routes, the storage and the answers that reveal nothing recommended by Claude:

- **A student who forgot their password resets it with a code (planned rule R25).**
  1. `POST /api/v1/accounts/password/reset/code` (`email`, `language`, D57) always answers **202 with no body**, whatever the email: an account's existence is never revealed. Only for an active **student** account does it keep a pending reset and email a 6-digit code; a staff or administrator email, an unknown one or a deactivated account sends nothing (their passwords are the administrator's to reset, or configuration's). R24's rules apply: a code lasts **15 minutes**, **5** wrong codes void it, and a new code is sent only **60 s** after the last one; within the wait nothing is sent and the answer is the same 202 (the page says a code is on its way if an account exists, and that a new one can be asked for after a minute).
  2. `POST /api/v1/accounts/password/reset` (`email`, `code`, `newPassword`) sets the new password (R15's 8 to 128 characters) and removes the pending reset: **204**. A wrong, expired or voided code answers as R24 does (`Account.CodeWrong`, `Account.CodeExpired`, `Account.CodeAttemptsExceeded`, 422); **no pending reset for the email answers `Account.CodeWrong`**, so the route reveals nothing either. It does not sign in.

  A pending reset is kept in its own table (`PendingPasswordResets`: the account, the code's hash, when it was sent and expires, the wrong attempts), one per account; a new request replaces it. The plain code is never stored.
- **Every role changes its own password (planned rule R26).** `PUT /api/v1/me/password` (`currentPassword`, `newPassword`), any signed-in account: the current password must match (`Account.CurrentPasswordWrong`, 422), the new one follows R15: **204**. The administrator's authenticator secret is unchanged.
- **The administrator resets a staff password.** `PUT /api/v1/accounts/staff/{id}/password` (`password`), within R18's reach (a manager or counter staff; a student's or an administrator's id is 404, as for route 26): **204**.
- **A changed password ends every other session.** Each account gets a **security stamp**, a new random value whenever its password changes (a reset, a change, the administrator's reset). The sign-in cookie carries it, and the check that already runs on every request (`SessionCheck`, R18) ends a session whose stamp differs, as it does today for a deactivated account or a changed role. The session that changed its own password gets a new cookie and stays signed in.
- **The emails** are in the page's language (D57). The reset email says that no password changes without the code and that the student can ignore it.

## Consequences

- README §3: notifications stay out of scope; the API sends two emails, the sign-up code (D53) and the password-reset code.
- Two schema changes, one migration that **M1 creates**: the `SecurityStamp` column on `Accounts` (existing accounts get one), and the `PendingPasswordResets` table.
- New routes (numbered after route 34 in the implementing PR), rules R25 and R26 in §5, the use cases in §6, `Account.CurrentPasswordWrong` in the error mapping.
- The UI: *Forgot your password?* on the student sign-in page (two steps, as Register: the email, then the code and the new password, with *Confirm password*, PW1's check), *Change password* for every role (the student's *Me*, the staff rail, the administrator's page), and a *Reset password* action on each staff account row.
- The end-to-end tests and Postman read the reset code from the development route (route 34), which reads the newest code for an address from the pickup folder: it needs to tell a reset code from a sign-up code only if one address gets both, which the tests avoid.
- The live check, a reset code received in a real `@info.uaic.ro` inbox, needs a Gmail refresh token less than 7 days old (D56, README §17).
- Not done: a reset for staff by email, passwordless sign-in, password history or strength meters beyond R15.
