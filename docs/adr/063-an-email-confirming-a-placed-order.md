# ADR-063: An email confirming a placed order

- **Status:** Accepted
- **Date:** 2026-12-07 (Sprint 7, item 11)
- **README:** §15 D63 · §12 Sprint 7 (item 11); amends D53 and D58 (notifications were out of scope, the two code emails the only ones) · later §3, §7, §8.5 and §11 in the item's PR

## Context

README §3 has kept notifications out of scope since the start, and D53 and D58 repeated it: the sign-up code and the password-reset code are the only emails the API sends. That was the team's own choice to protect the deadline, not the brief's. Since D55 and D56 the API sends real email (Gmail's HTTP API from the team account, a pickup folder in Development), so one more email costs little. M1 took Claude's suggestion of a confirmation on 7 Dec 2026, with Claude's recommendation.

## Decision

Chosen by M1 on 7 Dec 2026 (all as recommended):

- **`PlaceOrder` (route 12) sends the student one email after the order is saved:** the menu day, the pickup window, each dish with its quantity and price, and the total, in RON. Only on placing: a change (route 28) or a cancel (route 13) sends nothing.
- **In the page's language**, as the sign-up and reset codes: `PlaceOrder`'s request gains an optional `language` (`ro`, `en` or `fr`; any other or none is English, D57). No language is stored on the account.
- **A send that fails never fails the order:** the order is saved and answered 201 as before; the failure is logged. The email is sent after the save, so a refused order sends nothing. (As the reset code's send, the one place where `cqrs` rule 1.5 lets an outside failure pass.)
- **It is not a ticket:** the email holds no link (the app has no public address) and no QR code; the student's ticket stays in the app (D64).
- README §3: *Out of scope* keeps payments and other notifications (reminders, changes, cancellations, the counter's marks); the confirmation joins the two code emails as the three the API sends.

## Consequences

- A student has a record of each order outside the app, in their university inbox.
- `PlaceOrder` waits for the send (a pickup-folder write in Development and tests; about a third of a second through Gmail). Accepted: a queue would be more code for no visible gain. The hard-rule load test uses the pickup folder or the tests' fake sender, so its timing does not change.
- With real email, the Gmail refresh token of the team account expires every 7 days while the OAuth app is in Testing mode (D56): before a live demo of this email, M1 makes a new one (README §17).
- Tests: the handler sends once after a successful save, nothing on a refusal, still 201 when the send fails; the email's text and HTML in the three languages, every name and dish HTML-encoded except Romanian and French letters (as L6 found, `WebUtility.HtmlEncode` turns them into entities); integration through the pickup folder or the fake sender; Postman unchanged but for the optional field.
- Not done: emails on a change, a cancel, a pickup or a no-show; a reminder before the cutoff; a choice to switch the email off.
