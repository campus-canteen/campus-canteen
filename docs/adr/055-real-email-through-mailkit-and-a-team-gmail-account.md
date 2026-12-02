# ADR-055: Real email through MailKit and a team Gmail account

- **Status:** Accepted
- **Date:** 2026-12-02 (Sprint 6, item 13)
- **README:** §15 D55 · §12 Sprint 6 (item 13) · §17
- **Amends:** [ADR-053](053-student-email-verification.md) (how the email leaves the API)
- **Amended by:** [ADR-056](056-gmail-api-instead-of-smtp.md) (Gmail drops SMTP password sign-in from us: the code goes through Gmail's API with OAuth2; the MailKit SMTP adapter stays for another relay)

## Context

D53 added student sign-up with a 6-digit code emailed to a university address. It also built the port `IEmailSender` and two adapters: SMTP on .NET's `System.Net.Mail.SmtpClient`, and a pickup folder for Development. No real message has been sent yet: Development writes files, and `appsettings.json` names no server.

On 2 Dec 2026 M1 asked that a student actually receive the code and use it in the app, choosing "the solution that will be best for our app, not just the fastest to implement". M1 also decided:

- **Live means on our machines.** The API runs locally, as it does today, and sends real email. There is no hosted deployment.
- **The sender is a dedicated team Gmail account**, used for nothing else. The team does not own a domain, and the faculty's mail server was not chosen.

## Decision

- **MailKit replaces `System.Net.Mail.SmtpClient`** in the SMTP adapter. Microsoft's documentation does not recommend `SmtpClient` for new development and points to MailKit. `SmtpClient` has no timeout that applies on the async path, so a stuck server would hold the sign-up request open. It also has no OAuth2 and only one TLS flag. MailKit (MIT, pinned) gives explicit STARTTLS or SSL on connect, a timeout (`Email:Smtp:TimeoutSeconds`, default 15), cancellation, and a well-formed MIME message through MimeKit. Only the mail server's own failures become `Email.SendFailed` (503): a refused command, a protocol, authentication or TLS failure, a socket or I/O failure, or the timeout. Any other exception is still a bug. A failure is logged with its kind and the server's reply, never the password or the code.
- **Email:Smtp:Security** (`StartTls` by default, `SslOnConnect`, or `None` for a local test server) replaces `EnableSsl`. The settings check at startup also asks, in SMTP mode, for a sender that parses as an address, and for a password whenever a user name is set.
- **The message keeps the code out of spam.** It is `multipart/alternative`: the text the handler writes today, plus a minimal HTML part with the code in large type and no images, links or tracking. It carries `Auto-Submitted: auto-generated` (RFC 3834). Its `From` is the Gmail account's own address, so the DKIM signature Gmail adds for `gmail.com` passes SPF, DKIM and DMARC. The subject keeps the code, so it shows in a phone's notification. The pickup folder writes only the text part, which route 34 reads, so Development and the tests are unchanged.
- **The sending account lives in configuration only.** In `http-live-mail`, a new launch profile in Development, the SMTP settings point at Gmail: `smtp.gmail.com`, port 587, STARTTLS. The account's user name, its **app password** (which needs 2-Step Verification on the account) and the sender address go into **user secrets** on each machine that sends live, or the environment. The API project gets a `UserSecretsId`. Nothing about the account is committed, and changing provider later (a domain of our own with a mail service, or the faculty's server) changes settings, not code.
- **Real email is opt-in.** Development without the profile, CI, Newman, Playwright and the integration tests keep the pickup folder, the development route and the fake. With the profile, route 34 is not mapped (D53 maps it only with the pickup folder), so the code can come only from the inbox.
- **The register page tells the student to check their spam or junk folder** on the code step.

**Weighed and not chosen:**

- **OAuth2 (XOAUTH2) to Gmail:** it needs no stored password, but it needs a Google Cloud project and a consent screen, and an app left in testing mode loses its refresh token every 7 days.
- **Gmail's HTTP API:** the same OAuth2 cost, and it ties the code to Google.
- **A transactional email service (Brevo, Amazon SES, Resend):** without a domain of our own it would send as a gmail.com address it may not sign for, and DMARC fails. It is the upgrade path if the team buys a domain, as a change of configuration.

## Consequences

- One new package, MailKit, with MimeKit; the PR that adds it states the licence and the reason. The SMTP adapter is tested against an in-process SMTP server, so coverage stays at 100 % with no new exclusion.
- README §17 explains how to send real email on a machine: the three secrets and the launch profile. §8.2 and §11 change with the code.
- **Limits we accept:**
  - Gmail sends to about 500 recipients a day per account, far above a demo.
  - Google may ask the account to verify itself again after unusual sending.
  - A first message may land in spam at the university's mail server, which is why the page mentions spam.
  - A bounce (a mistyped address) is not reported back; the student asks for a new code after 60 s.
- Before the step is merged, M1 checks it live: a code sent to a real `@info.uaic.ro` address is received and accepted. No real address is written in the repository.
