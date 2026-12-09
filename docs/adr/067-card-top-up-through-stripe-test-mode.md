# ADR-067: Card top-up through Stripe's test mode

- **Status:** Accepted
- **Date:** 2026-12-10 (Sprint 8, item 1)
- **README:** §15 D67 · §12 Sprint 8 (item 1, its last step); extends D66 · later §7, §8.2, §8.5, §11 and §17 in the step's PR

## Context

D66 lets counter staff credit cash to a student's wallet. A student should also be able to top up by card from the app. A real payment provider brings secrets, a callback from outside the app, and a duty never to handle card numbers ourselves. M1 chose on 10 Dec 2026 to add it as a second step after the counter's top-up, using Stripe's test mode.

## Decision

Chosen by M1 on 10 Dec 2026 (as Claude recommended):

- **Stripe Checkout in test mode only.** The student picks an amount (10 to 500 RON) on *Wallet*. The API creates a Checkout Session and answers with its URL, and the browser goes to Stripe's own page. **The app never sees a card number.** Stripe's test cards are the only cards it accepts.
- **The money is credited only by Stripe's webhook,** never by the browser coming back:
  - The API verifies the event's signature with the webhook secret.
  - On `checkout.session.completed`, it credits the wallet once, keyed by the session's id, so a webhook delivered twice credits once.
  - The success page only reads the balance, which may arrive a moment later.
- **The keys are user secrets** (`Stripe:SecretKey`, `Stripe:WebhookSecret`), as the Gmail ones (D56); none is ever committed.
- **The API refuses to start with a live key** (`sk_live_…`). This project never takes real money.
- **Without keys, the API uses a fake provider,** as the pickup folder stands in for email: in Development and the tests, its checkout page succeeds at once and credits through the same webhook code.
- **Locally,** the Stripe CLI (`stripe listen --forward-to localhost:5080/...`) delivers the webhooks to the API on M1's machine. There is no hosted deployment (M1, 2 Dec 2026).

## Consequences

- A student tops up alone, with a card, from the app; the counter's cash top-up stays.
- Running it for real needs M1's Stripe test account, its keys in user secrets and the Stripe CLI running. README §17 says how; Claude never sees a key.
- One new route for the student (start a card top-up) and one anonymous route for Stripe (the webhook, accepted only with a valid signature). `RouteAuthorizationTests` covers both.
- Tests use a fake Stripe client and signed test events: a bad signature, the same event twice, an unknown session, the amount checked against the session's.
- Not done: saved cards, refunds back to a card, any live payment.
