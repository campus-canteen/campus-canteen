# ADR-059: Counter staff undo a pickup or a no-show on the order's day

- **Status:** Accepted
- **Date:** 2026-12-03 (Sprint 7, item 3)
- **README:** §15 D59 · §12 Sprint 7 (item 3) · later §4 (the state machine), §5, §6, §7, §8.5 and §11 in the item's PRs

## Context

At the counter an order is marked *Picked up* (R7, on its menu date) or *No-show* (R6, after its pickup window). Both are final in the order's state machine (§4): any further transition is `Order.InvalidTransition` (409). A tap on the wrong row, which a busy counter makes, cannot be put right, and the day report and the forecast's history keep the mistake. README §12's backlog held "counter staff undo a mark" for a later sprint; M1 took it into Sprint 7 on 2 Dec 2026 and chose how long an undo stays possible.

## Decision

Chosen by M1 on 2 Dec 2026 (until the order's day ends), with the route and the answers recommended by Claude:

- **Two new transitions (planned rule R27):** `PickedUp → Placed` and `NoShow → Placed`, by **counter staff**, **only on the order's menu date** by the canteen's clock (`TimeProvider`), at any time that day. Another day is `Order.NotOnMenuDate` (422), the code R7 already uses; an order that is neither picked up nor a no-show is `Order.InvalidTransition` (409).
- **One slice, `UndoOrderMark`:** `POST /api/v1/orders/{id}/undo-mark`, Counter staff, **204**, beside routes 14 and 15. Its number is set in the implementing PR.
- **Back to `Placed`, nothing else moves.** Marking an order never moved stock or a booking (the portions were reserved when it was placed), so undoing one moves none either. An order back in `Placed` can be marked again as usual: picked up at once (R7), or a no-show once its window has ended (R6).
- **What follows by itself:** the counter's day of orders, today's dashboard and the day and period reports read the order's state, so they show the undo at their next read. The forecast's demand (D6: `Placed` + `PickedUp` + `NoShow`) is unchanged by an undo.
- **No undo log.** Like the marks themselves, an undo is not recorded separately; the order's state is the record.

## Consequences

- §4's state machine gains the two arrows; R6 and R7 stay as written; R27 joins §5.
- The counter page shows *Undo* on a row that is picked up or a no-show while the day is the order's own, and says "…: back to waiting." after it; the API's refusal shows as any other.
- No schema change and no migration.
- Not done: an undo of a cancellation (stock and the booking would have to be taken again, and the cutoff has a meaning there), an undo on a later day, or by the manager.
