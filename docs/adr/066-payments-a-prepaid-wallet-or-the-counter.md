# ADR-066: Payments: a prepaid wallet, or paid at the counter

- **Status:** Accepted
- **Date:** 2026-12-10 (Sprint 8, item 1)
- **README:** §15 D66 · §12 Sprint 8 (item 1); amends §3 (payments were out of scope) · later §4, §5, §6, §7, §8.2, §8.5 and §11 in the item's PRs

## Context

README §3 has kept payments out of scope since the start, to protect the deadline. That was the team's own choice, not the brief's. By the end of Sprint 7, every slice of the brief was done and in the UI, the brief's backlog was empty, and M1 asked for big features for Sprint 8 (10 Dec 2026). Payments were Claude's first suggestion. Today an order costs nothing: the ticket shows a total, and nothing records whether it was paid.

Two facts of the code shape the decision:
- An order line keeps no price; the price is read from the dish when it is shown. A charge needs the price as it was when the order was placed.
- An order has no foreign key to its student's account.

## Decision

Chosen by M1 on 10 Dec 2026 (all as Claude recommended):

- **Each order says how it is paid:** `Wallet` (charged from the student's prepaid balance when it is placed) or `AtCounter` (paid in cash when it is picked up). The student chooses when placing it. Route 12 gains `payment`, and a request without one is `AtCounter`, so every existing client keeps working. The method never changes after placing.
- **A `Wallet` aggregate per student,** with an **append-only ledger**:
  - entries are top-ups, charges and refunds, plus a payout when an account is deleted (D68);
  - the balance is the sum of the entries, never stored apart from them and **never below zero**;
  - its `Version` token works as `DailyMenu`'s does, so two orders at once cannot spend the same money. A lost race is retried once (R5, D1).
- **Each order line keeps its unit price at ordering time** (a model change, made by M1's migration; existing orders take their dish's current price). The total is the sum of the lines.
- **Rules for a `Wallet` order:**
  - **Placing it:** `PlaceOrder` charges the total in the same save as the order; a balance below the total is refused, and nothing is saved.
  - **Changing it:** `UpdateOrder` charges or refunds the difference in the same save, refused like a new order if the balance is too low.
  - **Cancelling it:** a cancel before the cutoff (R2) refunds the whole charge.
  - **A no-show** keeps the charge. The food was cooked for the student. An undo (R27) moves no money.
- **An `AtCounter` order** is paid when it is picked up: *Picked up* means the cash was taken, and the day's takings count it then. A no-show at the counter was never paid.
- **Top-up, first at the counter:** counter staff credit cash to a student's wallet (found by email), from 1 to 500 RON per top-up. Each top-up records who credited it and when. Online card top-up is D67.
- **The student sees** their balance and its history on a new *Wallet* page and chooses the method on the ticket. A `Wallet` choice shows the balance after the order, and can't be chosen when the balance is too low.
- **The manager sees** the takings in the reports: per day, the money taken (wallet charges kept, counter payments on pickup), the refunds, and the money kept from no-shows; the period report sums them, and the CSVs carry them.
- README §3: *In scope* gains payments as above. *Out of scope* keeps notifications, nutrition data and several canteens.

## Consequences

- An order has a real price, and a no-show costs a wallet-paying student their meal.
- New routes:
  - the student's wallet (balance and history);
  - the counter's top-up;
  - the takings in routes 17 and 30.

  `PlaceOrder`, `UpdateOrder`, `CancelOrder` and the counter's marks change. Error codes are added for a low balance, a top-up out of range and an unknown student.
- **M1's migration:** a `Wallets` table and a `WalletEntries` table (a unique reference per entry, so the same charge, refund or top-up is never written twice); `OrderLines.UnitPrice`; `Orders.Payment`.
- The hard rule gets a second guard: a load test where two orders of one student race for the last money in the wallet.
- Tests: the ledger's rules in the domain; each handler's charge, refund and refusal; integration with the database's balance after each case; Postman for every new code; e2e for a wallet order end to end and for a top-up at the counter.
- In the UI (W3): routes 16 and 27 also give each order's `payment` and `total`, so the order's page and the counter's rows say what was paid and what cash to take. The student's choice starts on *At the counter* for every new order.
- Not done: paying for a group, discounts, receipts as PDF, a balance going negative, refunding a no-show, a list of the top-ups and payouts by day (M1, 13 Dec 2026: the counter's answer to each already names the student, the amount and the balance).
