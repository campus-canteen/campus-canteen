# ADR-053: Students sign up with a university email and a code sent to it

- **Status:** Accepted
- **Date:** 2026-12-02 (Sprint 6, item 11)
- **README:** §15 D53 · §3 · §12 Sprint 6 (item 11); amends D42 (only students register) and, for one route, D17 (versioning)
- **Amended by:** [ADR-058](058-password-change-and-reset.md) (the password-reset code is a second email, sent by R24's rules); [ADR-055](055-real-email-through-mailkit-and-a-team-gmail-account.md) (the SMTP adapter on MailKit, a team Gmail account, real email on a machine through the `http-live-mail` profile); [ADR-063](063-an-email-confirming-a-placed-order.md) (a placed order is confirmed by email: notifications are no longer wholly out of scope)

## Context

Since Sprint 5 (D42) anyone can make a student account with any email: `POST /api/v1/accounts/register` creates the account at once, and nothing checks that the address exists or belongs to the person. The canteen serves the students of one faculty, and M1 asked on 2 Dec 2026 that a student account be added only after its email was verified, and only for university addresses ending in `@info.uaic.ro`. Every account already in the database (the Seed's students, `ana.check@student.example`, the staff, the administrator) must keep working. Staff and administrators have no sign-up (R18), so they are not affected.

Until now the API sent no email at all, and README §3 listed notifications as out of scope.

## Decision

Chosen by M1 on 2 Dec 2026 (the recommendations of the item's planning, accepted as a whole):

- **Only university emails sign up (new rule R23).** A student registers only with an email whose domain, the part after the `@`, is one of `Accounts:StudentEmailDomains` (default `["info.uaic.ro"]`), compared ignoring case; a subdomain is a different domain. Otherwise `Account.EmailDomainNotAllowed` (400). The rule applies at sign-up only: existing accounts, sign-in and the staff accounts the administrator creates are unchanged.
- **The account exists only after verification (new rule R24).** Sign-up has two steps:
  1. `POST /api/v1/accounts/register/code` (the slice `SendRegistrationCode`) (`email`, `name`, `password`) checks what registering checks today (R15, the email not taken) and R23, then stores a **pending registration**: the email, the name, the password's **hash**, the code's **hash**, when the code was sent and when it expires, and the wrong attempts. It sends a **6-digit code** (from a cryptographic random generator) to the email and answers **202** with the email, when the code expires and when a new one may be asked for. Asking again for the same email sends a new code, replaces the name and password, voids the old code and resets the attempts, but not before **60 s** after the last one (`Account.CodeResendTooSoon`, 429; its message names the seconds left, and the 202 already gave `resendAt`, so there is no `Retry-After` header: decided in EV1).
  2. `POST /api/v1/accounts/register/verify` (`email`, `code`) creates the student account from the pending registration and removes it: **201** with the account, as registering answers today; it does not sign in. A code lasts **15 minutes** (`Account.CodeExpired`, 422); a wrong code counts an attempt (`Account.CodeWrong`, 422) and after **5** the code is void (`Account.CodeAttemptsExceeded`, 422) until a new one is asked for; no pending registration for the email is `Account.RegistrationNotFound` (404); an email taken in the meantime is `Account.EmailTaken` (409).

  The lifetime, the resend wait and the attempts are settings (`Accounts:Verification:*`), validated at startup. Times come from `TimeProvider`. The plain password and the plain code are never stored. An expired pending registration is replaced by the next request for its email; nothing sweeps the table.
- **How the email leaves the API.** One port, `IEmailSender`, returning a `Result`, with two adapters chosen by `Email:Mode`: `Smtp` (an SMTP server from configuration: host, port, TLS, user, password and sender; the password only from user secrets or the environment, never committed) and `PickupFolder` (each message written as a file to `Email:PickupDirectory`, gitignored). `appsettings.json` asks for `Smtp`, so a deployment must name a server; Development uses the pickup folder; the integration tests use a fake sender. A message that cannot be sent is `Email.SendFailed` (503) and nothing is stored.
- **Development reads the code back.** `GET /api/v1/dev/mail/latest-code?to=` answers the last code written to the pickup folder for an address. It is mapped **only in Development** with the pickup folder, never in another environment. CI and Playwright run the API in Development, and Newman cannot read files, so the Postman collection and the end-to-end tests read the code from this route.
- **Route 20 is retired inside `/api/v1`** (an exception to D17's "a breaking change gets `/api/v2`"): `POST /api/v1/accounts/register` would let anyone skip verification, and its only clients (our UI, the end-to-end tests and the Postman collection) move to the new routes in the same pull request that removes it. The two new routes are added first, so `main` keeps working between the API and the UI steps.
- **Notifications stay out of scope.** The verification code is the only email the API sends; README §3 says so.

## Consequences

- README §3 names the verification email as the one exception to *notifications* being out of scope; §5 gets R23 and R24; §7 the new routes, the development route and route 20's retirement; §17 where a code goes in Development.
- A new table, `PendingRegistrations`, needs a migration, which M1 creates.
- The register page gets a second step for the code. It shows no countdown to the next code: the browser's clock is never the canteen's (D31) and the 202 carries no time now, so the page offers *Send a new code* at once and shows the API's 429, which names the seconds left (EV2). The end-to-end tests and the Postman collection register students with `@info.uaic.ro` addresses (SYNTHETIC, never real ones) and read the code from the development route.
- Without a mail server, sign-up cannot work outside Development; the project has no deployment, so this is recorded rather than solved.
- The 60-second wait and the 5 attempts limit one email at a time; they are not a rate limit on the API as a whole.
