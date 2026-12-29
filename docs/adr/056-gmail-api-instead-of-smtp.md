# ADR-056: The sign-up code leaves through Gmail's API, not SMTP

- **Status:** Accepted; where the credentials are kept is amended by [ADR-076](076-shared-development-secrets.md)
- **Date:** 2026-12-02 (Sprint 6, item 13)
- **README:** §15 D56 · §12 Sprint 6 (item 13) · §17
- **Amends:** [ADR-055](055-real-email-through-mailkit-and-a-team-gmail-account.md) (how the email reaches the team Gmail account)

## Context

D55 chose a dedicated team Gmail account and SMTP with an app password, through MailKit. Step EM1 built that adapter and tested it against an SMTP server in the test process, and every automated check passed. M1's live check then failed: Gmail closed the connection during sign-in and gave no reason.

On 2 Dec 2026 we checked where the failure came from:

- Python's own SMTP client got the same disconnect, so neither our code nor MailKit causes it.
- A made-up account got the same disconnect. Gmail normally answers a wrong account with `535 Username and Password not accepted`, so the team account and its app password are not the cause.
- The result was the same on ports 587 (STARTTLS) and 465 (SSL), and on two networks: the home network and a phone's mobile data.
- The TLS certificate was Google's own (Google Trust Services, `smtp.gmail.com`), so nothing on the machine or the network was intercepting the connection.
- Google still documents app passwords for personal accounts, with no end date.

Gmail's SMTP password sign-in is therefore unusable for us, for a reason only Google could give. On 2 Dec 2026 M1 chose to keep the team Gmail account and send through Gmail's HTTP API instead, as part of item 13.

## Decision

- **The code is sent through Gmail's API**, `POST https://gmail.googleapis.com/gmail/v1/users/me/messages/send`, with the whole message base64url-encoded in `raw`. It is the same message D55 describes, built by the same `MimeMessageFactory`: a text part and a minimal HTML part, `Auto-Submitted: auto-generated`, and the account's own address in `From`. Gmail signs it for `gmail.com` as before, so SPF, DKIM and DMARC still pass. The call runs over ordinary HTTPS (port 443) and does not use SMTP's sign-in.
- **The API is authorised with OAuth2, scope `https://www.googleapis.com/auth/gmail.send` only.** That scope can send mail and nothing else (no reading). Google classes it as sensitive, not restricted. The adapter exchanges a stored **refresh token** for an access token (`POST https://oauth2.googleapis.com/token`) and keeps the access token until shortly before it expires. Two plain `HttpClient` calls do this, so no Google client package is added; Google's libraries are large for two requests.
- **The Google side, set up once by M1 with the team account:**
  - a Google Cloud project with the Gmail API enabled;
  - an OAuth consent screen, External, left in **Testing**, with the team account as its only test user. Google publishes an app only with a homepage URL and a privacy policy URL, and the app runs only on our machines, so it has neither. In Testing, Google expires a refresh token after **7 days**: before a live use, M1 gets a new one through the Playground and stores it, a change of secrets only (README §17). Publishing, which makes the token last until it is revoked or unused for about six months, waits until we need it;
  - an OAuth client;
  - the refresh token, obtained through Google's OAuth 2.0 Playground with the project's own client (with Google's own client the Playground revokes it after 24 hours). We write no code for this.
- **The credentials live only in user secrets (or the environment):** `Email:Gmail:ClientId`, `Email:Gmail:ClientSecret` and `Email:Gmail:RefreshToken`, next to `Email:From`. The SMTP user name and app password are no longer needed. Nothing about the account is committed.
- **`Email:Mode` gains `GmailApi`, and `http-live-mail` uses it.** The startup check asks for the three Gmail settings in that mode. Development, CI, Newman, Playwright and the integration tests keep the pickup folder, route 34 and the fake, as D53 and D55 set.
- **Failures are `Email.SendFailed` (503), as in D55.** The causes are a refused token (`invalid_grant`, for example a revoked token), an error status from either call, a network failure or the timeout (`Email:Gmail:TimeoutSeconds`, 15). Each is logged with Google's error code and message, never the token, the secret or the code.
- **The SMTP adapter on MailKit (EM1) stays as `Mode` `Smtp`,** tested as it is. It is the path for a relay that accepts password sign-in, such as the faculty's server or a domain of our own, chosen in settings.
- **Tests:** the Gmail adapter is tested through route 32 against a fake HTTP handler that answers for both Google endpoints. The endpoints' addresses are settings that default to Google's. A test covers a sent message (its `raw` decodes to the message with both parts), a refused token, an error from the send and the timeout.

**Weighed and not chosen:**

- **XOAUTH2 over SMTP:** it needs the same Google setup but still goes through SMTP's sign-in, the step Gmail drops. Nothing shows that it would be answered.
- **Google's .NET client library (`Google.Apis.Gmail.v1`):** a large dependency for two HTTP requests.
- **The faculty's mail server:** probably the best delivery to `@info.uaic.ro`, but it depends on the faculty giving access. The SMTP adapter stays ready for it.
- **A transactional email service:** without a domain of our own its mail fails DMARC (ADR-055).

## Consequences

- No new package. One new adapter, a `GmailApi` mode, and three secrets in place of two. `http-live-mail` changes mode, and README §17 explains the one-time Google setup and the secrets.
- M1 sets up the Google side once, guided by the step. The live check is as in ADR-055: a code received at a real `@info.uaic.ro` address and accepted, and a wrong token shown as `Email.SendFailed`.
- **Limits we accept:**
  - The account's daily Gmail sending limit still applies, far above a demo.
  - The refresh token lasts 7 days, and it also stops working if it is revoked or if the account's password changes (Google revokes Gmail-scoped tokens then). The fix is always a new token from the Playground, a change of secrets only. An expired token is `Email.SendFailed`, and the log says `invalid_grant`.
  - Publishing the app would need a homepage and a privacy policy page; if a long-lived token is ever needed (a demo away from M1's machine, for example), that is a decision of its own.
  - If Gmail refuses the API too, the remaining paths are the faculty's server through the SMTP adapter, or a domain of our own.
