# ADR-081: Card fields inside the wallet page

- **Status:** Accepted
- **Date:** 2026-12-30 (Sprint 9, item 10)
- **README:** §15 D81 · §5 R35 · §6 UC-35 · §7 routes 46 and 48 · §8.5 · §12 Sprint 9 item 10 · §17
- **Amends:** [D67](067-card-top-up-through-stripe-test-mode.md) (where the card is typed)

## Context

With D67 the browser left the app for Stripe's own page and came back. M1 saw another team's app where the card is typed in a small window of the app itself, and asked for the same. Stripe offers two ways to do it on the same Checkout Session: *Embedded Checkout* (its ready-made form in a frame) and the *Payment Element* (`ui_mode: elements`: only the card fields are Stripe's, the rest of the form is ours).

## Decision

Chosen by M1 on 30 Dec 2026 (as Claude recommended): **the Payment Element, in the app's own dialog.**

- *Wallet* takes the amount (20, 50 or 100 RON at a press, or typed), and route 46 opens a Checkout Session and answers with its `clientSecret` and our `publishableKey`. The dialog shows the card fields in the page's colours and language, with our own *Pay* button.
- **The app still never sees a card:** the fields are Stripe's frames. **Only Stripe's signed webhook credits the wallet**, as before: the dialog closing says the payment went through, and the page then reads the balance until it moves.
- **Stripe is still told no name or email by the canteen.** Stripe needs an email to confirm a payment, which its own page used to ask for; the dialog asks for it, empty, and only Stripe gets what the student types.
- Cards only: Link and the device wallets are off, so nothing but a card is offered.
- A bank's check (3-D Secure) opens over the page. One that must take the whole page comes back to `Stripe:ReturnUrl`.
- **`Stripe:PublishableKey`** (`pk_test_…`) joins the settings. It is not a secret, but it belongs to the same account as the secret key, so it is kept beside it in the shared secrets (D76). A live one, or a secret key put in its place, stops the API from starting.
- **The fake provider has no card fields:** its checkout has no key, the dialog says so, and *Pay* calls route 48, now a `POST` that answers 204.

## Consequences

- The student never leaves the app, and a cart not yet saved is no longer at risk on the way out.
- Stripe.js is loaded from `js.stripe.com` (Stripe allows no copy of it), only when a card is first asked for. Its version, `endive`, is the API version Stripe.net uses: they are raised together. A Content Security Policy, if the app gets one (item 6), must allow it.
- Closing the dialog while a payment is on its way cannot stop it, so the page then follows the balance and claims nothing.
- Stripe's fields say what is wrong with a card themselves, so the dialog adds a message only for what they do not say: a failed bank's check or a wrong email.
- Specs use a stand-in for Stripe.js; end to end and Newman use the fake provider. The real fields are checked by hand (README §17).
- Rejected: *Embedded Checkout* (less work, but a form with Stripe's look inside ours); a card form of our own (the card's number would pass through the app).
