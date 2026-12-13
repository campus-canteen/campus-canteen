# ADR-065: Students rate the dishes they picked up

- **Status:** Accepted
- **Date:** 2026-12-07 (Sprint 7, item 13)
- **README:** §15 D65 · §12 Sprint 7 (item 13) · later §4, §5 (R31), §6, §7, §8.2, §8.5 and §11 in the item's PRs

## Context

The manager sees what was cooked, ordered, picked up and turned away (routes 17 and 30, R19), and a forecast of demand, but not whether students liked what they ate. A thumbs up or down after lunch is the smallest signal that answers it. M1 took Claude's suggestion on 7 Dec 2026, with Claude's recommendation.

## Decision

Chosen by M1 on 7 Dec 2026 (all as recommended):

- **Planned rule R31: a student rates each dish of their own picked-up order, thumbs up or thumbs down, until 7 days after the order's menu day** (canteen-local, by `TimeProvider`), and may change a rating in that time. No comments: nothing to moderate or translate. An order that is placed, cancelled or a no-show cannot be rated, nor a dish that is not on it.
- **One `DishRatings` table** (order, dish, the student, up or down, when), **unique per order and dish**; a rating is replaced, never added twice. It is not part of the `Order` aggregate, so rating never touches the order's `Version` (the counter's marks and a rating cannot conflict). **M1's migration.**
- **One new route, 42 `RateOrderDishes`:** `PUT /api/v1/orders/{id}/ratings` (`ratings`: a list of `{ menuItemId, liked }`), the student's own order only, 204. Refusals: another student's order or an unknown one 404; not picked up 409; after the 7 days 422; a dish not on the order 400. The student's orders (route 16) give each line its `liked` (`true`, `false` or `null`), so the order page shows them.
- **The manager sees them in the period report (route 30):** per dish, the thumbs up and the ratings in the period, and the share of thumbs up; *Export CSV* gains the two columns. A dish with no rating shows a dash, never 0 %.
- **The UI:** on a picked-up order's page, a thumbs-up and a thumbs-down button per dish (`aria-pressed`), saved at once; the reports page's per-dish table gains *Liked*.

## Consequences

- The manager can see which dishes students liked, beside how many they ordered; the forecast does not use ratings (R10 unchanged).
- Ratings are few at first and can be skewed (only those who care rate); the report shows the count next to the share so a 100 % from one rating reads as such.
- Tests: R31 in the domain (picked up only, the 7 days at the edge, replace, a dish not on the order), the handler, the route's codes, the report's sums and the dash, the migration's unique index; Postman requests for each code; specs for the buttons and the report's column; an e2e that picks up an order, rates it and reads the report.
- Not done: SYNTHETIC ratings in the seed (until a demo needs them, the report shows dashes for the seeded history), comments, stars, ratings of a whole order, ratings shown to students, ratings in the forecast.

## As built (RT1, the API)

Three details the decision left open, settled when the API was built:

- **Route 16 says whether an order can be rated today** (`canRate`, from `DishRating.IsOpen`: picked up and no later than 7 days after its day by the canteen clock), so the UI shows the buttons without a rule of its own.
- **Route 30 counts only ratings on picked-up orders** (Sprint 7 review, finding 2): an undo (R27, D59) leaves an order's ratings in place, since they are another aggregate, so a pickup taken back, then marked a no-show, would otherwise still count a rating of a meal nobody collected.
- **Route 30 also gives each dish `likedShare`**, the share of thumbs up rounded to 4 decimals as `noShowRate` is, and `null` when the dish has no rating: the dash is the API's answer, not the UI's guess.
- **A rating without `liked` is refused** (`DishRating.LikedRequired`, 400), never read as thumbs down. The request's other refusals have their own codes: `DishRating.EmptyRatings`, `MenuItemRequired`, `DuplicateDish`, and `DishRating.DishNotOnOrder` (400), `DishRating.OrderNotPickedUp` (409), `DishRating.RatingClosed` (422). Two first ratings of one dish at once (a double tap) collide on the unique index; the loser is retried once and changes the winner's rating, as `SaveCart` does.

## As built (RT2, the UI)

- The order page shows *How was it?* with a thumbs up and a thumbs down per dish while route 16 says `canRate`; each press saves that one dish at once and is said in a live region. Pressing the thumb already pressed sends nothing, since a rating can be changed but not taken back. While a rating is on its way the buttons are `aria-disabled` and ignore presses instead of being `disabled`, which would drop the focus from the button just pressed.
- The period report's dish table ends with *Liked*: the share as a whole percent and of how many ratings (*67 % of 3 ratings*), or a dash heard as *Not rated*. Its CSV adds *Thumbs up* and *Ratings* as counts.
- **No end-to-end test rates a dish.** The e2e API runs with a 00:00 cutoff, so today is always closed and no order can be picked up there, just as the counter's handing out (C2). The integration tests rate real picked-up orders through the API, and the order page's specs cover the buttons. The publisher's end-to-end flow reads the unrated dash and the CSV's two new columns.

## As built (Sprint 8, S1)

- The Seed tool now writes SYNTHETIC ratings: about 40 % of the picked-up orders get a thumbs up or down for every dish, through `DishRating.Rate`, each dish with its own liked share, from a second random stream so a seed's orders are unchanged (README §10.3). The *Not done* item above about the seed is done; the rest of that list stands.

## As built (Sprint 8, S3)

The gap above is closed by the late end-to-end run, `npm run e2e:late` (`frontend/playwright.late.config.ts`, flows in `frontend/e2e-late/`), which starts the API with a 23:59 cutoff on a fresh database of its own. Its one flow publishes today's menu, has a student order two dishes for today, lets the counter scan the ticket with the stand-in camera and mark it picked up, has the student rate one dish up and the other down, and reads *Liked* (*100 % of 1 rating*, *0 % of 1 rating*) and the CSV's *Thumbs up* and *Ratings* in the manager's period report. CI runs it after the main run.
