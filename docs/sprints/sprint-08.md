*[CampusCanteen](../../README.md) · [README §12, Sprint plan](../readme/12-sprints.md) · Sprint 8*

# Sprint 8: Payments, a profile and the student's own data

*Planned at the end of Sprint 7 by M1 with Claude (10 Dec 2026): the brief's backlog is empty but for the `v1.0.0` release and the demo, which stay on hold. M1 asked for big features: payments and the profile are Claude's suggestions, taken by M1 with every choice as Claude recommended. Notifications, the third suggestion, come in if time allows, else in Sprint 9 (which overlaps the winter break). The smaller items are the ones Claude first suggested. Item 9 was added by M1 on 11 Dec 2026, after the teacher's review of `main` at `d78c26d` (9.0/10): every finding is fixed this sprint, by the teammates; the presenting guide (item 6) and the presentation became M1's.*

**Goal:** an order has a real price and is paid, from a prepaid wallet or at the counter, and the money can be added in cash at the counter or by card; every account has a profile, and a student can see, download and delete what the canteen stores about them; the ratings of Sprint 7 show up where the manager plans, with data in every seeded database.

**Scope:**

1. **Payments** (D66, D67; amends §3). Each order is paid `Wallet` (charged when placed) or `AtCounter` (cash on pickup); route 12 gains `payment`, `AtCounter` when missing. A `Wallet` per student as an append-only ledger whose balance never goes below zero, with a `Version` so two orders cannot spend the same money (a second hard-rule load test). Each order line keeps its price at ordering time. `UpdateOrder` charges or refunds the difference, a cancel before the cutoff refunds, a no-show keeps the charge, an undo moves no money. Counter staff top up in cash (1 to 500 RON, audited); a student tops up by card through Stripe Checkout in test mode, credited only by Stripe's signed webhook, once per session; the API refuses a live key and uses a fake provider without keys. The student's *Wallet* page and the ticket's choice; the counter's *Top up*; the takings in the day and period reports and their CSVs. M1's migration.
2. **A profile and the student's own data** (D68; amends D57, D42 and R18). A profile for every role: the display name, the preferred language stored and used by every email; a student's hidden allergens kept on the account. *Download my data* (one JSON file, never the password hash). *Delete my account* with the current password, refused while an order is to collect or the wallet holds money, then the account removed and its records anonymised. The administrator deactivates and reactivates students. M1's migration.
3. **SYNTHETIC ratings in the seed.** `tools/CampusCanteen.Seed` gives picked-up orders thumbs up or down, a different liked share per dish, so the period report's *Liked* has data in every seeded database.
4. **Ratings where the manager plans.** The last 30 days' liked share beside each dish on *Dishes* and beside each dish's forecast on *Forecast*, read from the existing ratings; the forecast itself is unchanged (R10).
5. **An end-to-end test that rates a dish.** A Playwright project against an API whose cutoff is 23:59: an order placed, picked up, rated, then the period report's *Liked*; and the counter's scan finding today's order. It closes the gap ADR 065 records.
6. **The presenting guide for Sprint 7** (`docs/demo-guide.md`): the 15-minute order of the Sprint 7 presentation (student, counter, rating, report), what works before the 10:00 cutoff, and the Gmail token checked the day before (README §17).
7. **Notifications** (if time allows, with its own decision then; else Sprint 9): an outbox sent by a background service, an in-app centre, email by the student's choice, a reminder before the cutoff, a waitlist for a sold-out dish.
8. **Sprint-end `code-review` entry** (last, after every other item is merged), then a `fix/` PR for its findings.
9. **The teacher's review of 10 Dec** (D69; M1's item, 11 Dec 2026). The review of `main` at `d78c26d` (9.0/10, grade A: 0 Critical, 3 Major, 8 Minor) is recorded in `REVIEW.md`, and every finding is fixed, one PR each: **F1** HTTPS outside Development (MAJ-01); **F2** ESLint on the frontend in CI and every subscription torn down (MAJ-02, MIN-04); **F3** dependency scanning in CI and the coverage summaries on every run (MAJ-02); **F4** the report readers' own tests, then their long queries as named projections (MIN-01, MIN-06); **F5** parameter records for the 6–8-parameter signatures, `CancelOrderHandler` split, `Async` names and one type per file, with a test that the model matches the migrations (MIN-05); **F6** the chart builders and the student menu's `load` split (MIN-02, MIN-03); **F7** dedicated tests for the email adapters and the repositories (MIN-01); **F8** the development credentials out of the repository (MIN-08); **F9** the README and `PROMPTS.md` split into `docs/` chapters, keeping section numbers and IDs (MIN-07), last. MAJ-03 (almost all the work by one member) is answered by who does the items: each teammate authors their own. No migration and no new route.

Each item ships as one or more PRs. **Order (M1, 10 Dec 2026):** payments first (the domain and the API with M1's migration, then the counter's top-up and the UI, then the reports, then Stripe), then the profile (the API with M1's migration, then the UI), then items 3 to 6, which a teammate may take at any time; item 9's F1–F8 at any time too, F9 last of them on a day with no other PR open; notifications only once items 1 to 6 and 9 are merged, and the review last.

**Who:** M1 with Claude: payments and the profile (both migrations M1's), notifications if they come. Items 3 to 5 are open for teammates to pick (by §2's areas: the seed M5, the manager's pages M2, the end-to-end test M4); M1 with Claude takes any left. Item 9's fixes are the teammates' to pick, each authored by whoever takes it (suggested: F1, F5, F9 M3; F2, F6 M2; F3, F7 M5; F4, F8 M4). The presenting guide (item 6), the review with the `code-review` skill and the presentation, M1.

**Other README sections it changes, each in the item's PR:** §3 (payments and the profile, in this plan's PR), §4 (the `Wallet` aggregate, the order's payment and line prices), §5 (the new rules, from R32), §6 and §7 (the new use cases and routes, from route 43, and their error codes), §8.2 and §8.5 (new code and pages), §10 (the forecast page's ratings, as a display only), §11 (test counts, the second hard-rule load test, the new end-to-end project), §14 (risk 7), §15 (D66 to D68, in this plan's PR; D69 in item 9's plan PR), §17 (Stripe's test keys and CLI). Item 9: §7 (HTTPS outside Development), §8.5 (lint), §11 and §13 (lint, audits, coverage summaries, new tests), §17 (the generated credentials, `npm run lint`), then F9 moves every section into `docs/`.

**Deliverables**

- [x] Payments (D66): the `Wallet` aggregate and ledger, line prices, the order's payment; `PlaceOrder`, `UpdateOrder`, `CancelOrder` charging and refunding (W1); the student's wallet, the counter's top-up and payout, routes 43 to 45 (W2); tests, the wallet's hard-rule load test and Postman requests; M1's migration
- [x] Payments in the UI (W3): *Wallet*, the ticket's choice, the order's payment on its page and at the counter (routes 16 and 27 give `payment` and `total`), the counter's *Top up* and *Pay out*, with specs and an end-to-end flow
- [x] The takings in the day and period reports (routes 17 and 30, W2) and on Today, with their CSVs (W3), with tests and specs
- [x] Card top-up through Stripe's test mode (D67, W4): routes 46 and 47, the signed webhook, the fake provider and its page (route 48), the live-key refusal, *Top up by card* on the *Wallet* page, tests; README §17
- [x] The card top-up checked once by M1 with a test card and the Stripe CLI (§17)
- [x] The profile's API (D68, P1): routes 49 to 54 (the profile, the export, the deletion, the administrator's students), R36 and R37, R18 widened, emails in the stored language, M1's migration `AddProfile`, tests and Postman requests
- [x] The profile's pages (D68, P2): *Me* and the staff profile, the language and allergens saved, *Download my data*, *Delete my account*, the administrator's *Students*, with specs and end-to-end flows
- [x] SYNTHETIC ratings in the seed (item 3)
- [x] Ratings beside *Dishes* and *Forecast* (item 4), with specs
- [x] An end-to-end test that rates a dish (item 5): the late run, `npm run e2e:late` (an API with a 23:59 cutoff), orders, scans, picks up and rates today's order and reads *Liked* and the CSV; in CI after the main run
- [ ] The presenting guide for Sprint 7 (item 6)
- [ ] Notifications (item 7), if time allows, else moved to Sprint 9
- [x] The teacher's review (item 9, D69): `REVIEW.md` entry and ADR 069 (this plan's PR)
- [x] F1 HTTPS outside Development (MAJ-01): the redirect, HSTS, an always-`Secure` cookie and forwarded headers only from configured proxies, outside Development; 6 integration tests
- [x] F2 ESLint on the frontend in CI, subscriptions torn down (MAJ-02, MIN-04): `npm run lint` clean and in CI, every component subscription ending with its component, the review's naming findings fixed
- [x] F3 Dependency scanning in CI, the coverage summaries on every run (MAJ-02)
- [x] F4 The report readers' tests and named projections (MIN-01, MIN-06)
- [x] F5 Parameter records, `CancelOrderHandler` split, naming, the model-drift test (MIN-05)
- [x] F6 The chart builders and the student menu's `load` split (MIN-02, MIN-03): five files by chart kind behind `chart-options.ts`, `chooseMenuDate`
- [x] F7 Tests for the email adapters and the repositories (MIN-01)
- [x] F8 The development credentials out of the repository (MIN-08): generated per machine (`--dev-accounts`) and per CI run, read by the API, the e2e tests and Newman; existing accounts follow the file
- [x] F9 The README and `PROMPTS.md` split into `docs/` (MIN-07), last: the front page, `docs/readme/` (§1–§18), `docs/sprints/`, `docs/prompts/`
- [ ] Sprint-end `code-review` entry in `REVIEW.md` and the `fix/` PR for its findings (item 8, last)
