# ADR-047: Demand a sold-out dish turned away

- **Status:** Accepted
- **Date:** 2026-11-25 (Sprint 5, item 6)
- **README:** §15 D47 · §5 R19 · §10.3 · §10.6 · §10.7 · §7 · §8.2 · §11 · amends D45's weights

## Context

When a dish sells out, the portions counted for it (D6) are what the canteen had, not what students wanted: the demand is censored (§10.7). D45 weighs each dish by its share of the day's portions, so a dish that sells out every day looks less popular than it is, and the next menu gets too few portions of it. Sprint 5 item 6 asks for `PlaceOrder`'s `DailyMenu.SoldOut` refusals to be counted per dish and day, shown in the day report and available to the evaluation.

Four questions, answered by M1 on 25 Nov 2026:

1. **What counts?** The student UI already blocks a sold-out dish (*Sold out*, no add button), so the API refuses one only when a student's page was stale: someone took the last portions after it loaded. Options: API refusals only, or also a student's tap on a sold-out pan ("I wanted this", a new endpoint and UI). **Chosen: API refusals only.** The count is a lower bound of the demand turned away, and the README says so.
2. **Counted how?** Every refused request (a retry adds one, as does the D1 retry), or once per student, dish and day. **Chosen: once per student, dish and day**, with the portions first asked for. A student who gets the dish later that day (a portion came back from a cancel) is not counted: they were served.
3. **Where does it correct the forecast?** Only D45's dish weights, or also D6's daily series (which SSA and the baseline learn from). **Chosen: the weights only.** The series stays "portions in non-cancelled orders"; the Evaluate tool prints the portions turned away in its weeks next to its table, so a result can be read with them. The SYNTHETIC history has no refusals (the Seed tool sizes stock from the orders it plans), so a series change could not be shown on it anyway.
4. **How is it shipped?** Two PRs: the backend (table, recording, the report's field, weights, Evaluate, tests, Postman), then the frontend (Reports and Today).

## Decision

- **Recording (R19).** `PlaceOrderHandler`, when the menu refuses a line with `DailyMenu.SoldOut`, records a `SoldOutRefusal` (menu date, dish, student, portions asked for, the instant) through the domain port `ISoldOutLog`, then returns the same 409 as before. Only `SoldOut` is recorded, never `ItemNotOnMenu`, `PickupSlot.Full` or any other refusal; an order refused on its first sold-out line records that line only (the menu stops there).
- **Outside the unit of work.** `EfSoldOutLog` writes in its own `DbContext` scope and save, as `EfForecastLog` does (D37): the request's unit of work holds the menu with the reservations of the order's earlier lines, none of which may be saved, and the refusal must not touch the menu's `Version` token, or recording it could make another student's order a `Concurrency.Conflict`. A refusal already recorded for that student, dish and date is skipped; one that loses a race to a parallel request fails on the key and is only a warning. A failed write never changes the student's answer.
- **Table.** `SoldOutRefusals`: `MenuDate`, `MenuItemId`, `StudentId` (the key, in that order, so a retry cannot add a row and every read by date uses it), `Portions`, `AtUtc`. No foreign key: like the forecast log, it is a record of what happened, and a dish on a menu cannot be deleted anyway (R13). M1 creates the migration (D23).
- **Counting.** `DemandQueries.TurnedAway` is the one definition: the recorded refusals of students with no counted line (D6) of that dish on that date. The day report and the dish weights both start from it, as `CountedLines` is the one definition of demand.
- **Day report.** `GetDailyReport` gains `turnedAway`, per dish and for the day (portions). Shown on Reports and Today in the second PR.
- **Weights (amends D45).** A dish's share of a history day is its **demand** (portions counted plus portions turned away) over the menu's demand, times the menu's size. A menu whose only demand was turned away is no longer skipped. The response is unchanged.
- **Evaluation.** The Evaluate tool prints the portions turned away from the first evaluated week to the series' end, and on how many days; the actuals in its table leave them out.

## Consequences

- The censored-demand pitfall (§10.7) is measured, and corrected where it matters most for the manager: a sold-out dish's share of the next menu.
- The count is a lower bound: it sees only stale pages and races (and API clients), not the students who saw *Sold out* and chose something else or nothing. Counting those would need a "wanted" signal from the UI, which stays out of scope.
- One more table and one more write on the refusal path. The write is outside the order's unit of work, so it cannot break the hard rule (R4) or cause a conflict on the menu.
- The daily series, SSA and the baseline are unchanged; if a real canteen's history ever shows many refusals, adding them to D6's series is a new decision.
