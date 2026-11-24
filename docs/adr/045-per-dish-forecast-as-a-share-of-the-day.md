# ADR-045: The per-dish forecast is a share of the day's total

- **Status:** Accepted
- **Date:** 2026-11-24 (Sprint 5, item 4)
- **README:** §15 D45 · §10.3 · §10.5 · extends D5

## Context

The brief allows a forecast "per dish or in total". D5 chose the total first and kept per dish as a stretch goal, because SSA needs one continuous series and a dish's own series has gaps on every day it is not on the menu. Sprint 5 takes that stretch goal: the manager publishes a menu of chosen dishes and must set each dish's portions, and the total alone leaves the split to them.

Options:

1. **A forecaster per dish** (SSA or the baseline on each dish's own series): the gaps break SSA, and "the same weekday last week" has no value for a dish that was not served that day.
2. **A share of the day's total:** keep the one forecast that works (SSA or the baseline, D35, D36), and split each day's total over that day's menu by how much each dish has sold, relative to the other dishes on its menus.
3. **A regression on dish features** (category, price, weekday): more data than a canteen of a few dozen dishes has, and nothing to evaluate it against in the time left.

## Decision

Option 2.

- **Weight of a dish:** for every history day (the forecast's own range, `Ai:HistoryWorkingDays`) with a menu that has counted portions (D6), the dish's share of the day's portions times the number of dishes on that menu; the weight is the mean of those values. 1.0 is an average dish, 2.0 sells twice as much. Scaling by the menu's size makes the shares of a 3-dish menu and a 6-dish menu comparable. A dish on a menu nobody ordered from is skipped for that day (no data, as in D38); a dish nobody ordered on a menu that has orders counts with 0. A dish never served weighs **1.0** (an average dish), with 0 days served, so the manager can see it is a guess.
- **Split of a day:** for a target day with a **published menu**, each dish gets the day's portions × its weight ÷ the sum of the menu's weights, rounded by the **largest remainder**, so the dishes add up to the day's portions. The lower and upper bounds are split the same way and kept around the dish's portions. A day without a published menu has no dishes.
- **Every active dish's weight** is in the response too, so the Menus page can split a date's total over the dishes the manager is choosing before the menu exists.
- Pure code in `CampusCanteen.Forecasting` (`DishShares`), reads through a new port, `IDishDemandSource` (each menu's dishes with their counted portions, over `DemandQueries.CountedLines`, and the dishes). No new table, no migration; the forecast log keeps the day totals only (D37).
- **A suggestion (R10):** it sets no stock and changes no menu.

## Consequences

- One model is still fitted and evaluated (§10.6); the per-dish numbers are as good as the total and the stability of each dish's share. They are not evaluated separately.
- **Censored demand (§10.7):** a dish that sold out sold less than was wanted, so its weight is too low. The sold-out refusals Sprint 5 item 6 counts can later be added to its portions; until then the README names the limit.
- The response grows (`days[].dishes`, `dishWeights`), and the UI shows them (the Forecast page per day, the Menus page per chosen dish).
- On the SYNTHETIC seed every dish is on every menu, so the weights are stable (for example soup 1.20, apple pie 0.61); real menus that change every day give noisier weights for dishes served rarely, which `daysServed` shows.
