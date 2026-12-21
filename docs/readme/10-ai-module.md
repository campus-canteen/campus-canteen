*[CampusCanteen](../../README.md) · README §10 · [all chapters](../../README.md#chapters)*

# 10. AI module: GetDemandForecast

## 10.1 The question it answers

> "How many portions should the kitchen plan for each of the next 5 working days?"

The manager uses the answer when filling in `PortionsTotal` in `PublishDailyMenu`. **The forecast never changes stock or menus by itself (R10).**

## 10.2 Pipeline

```mermaid
flowchart LR
    S["Seed tool<br/>SYNTHETIC weeks"] --> DB[("SQLite")]
    APP["Real orders<br/>PlaceOrder / CancelOrder"] --> DB
    DB --> Q["Daily series query (Infrastructure)<br/>shared with GetDailyReport"]
    Q --> API["GET /api/v1/menu/forecast?days=5<br/>fits SSA on the series, per request"]
    API --> F["next working days<br/>with a 95 % interval"]
    API --> LOG[("ForecastLogs<br/>one row per request")]
    Q --> EV["Evaluate tool<br/>rolling backtest, same forecasters"]
    Q --> ACC["GET /api/v1/menu/forecast/accuracy?days=10<br/>one-day-ahead, D52"]
    ACC --> BT["Shared Backtest<br/>forecast vs baseline MAE/MAPE"]
    EV --> RP["MAE: model vs baseline<br/>written to README"]
```

## 10.3 Data

- **Series definition (decision D6):** one value per **working day** = total portions in orders for that date with status `Placed`, `PickedUp` or `NoShow` (cancelled orders are excluded; no-shows count because the food was cooked). The history may reach the last **finished** working day (today once its cutoff has passed, else the day before) and goes back `Ai:HistoryWorkingDays` (130). Working days without any counted portions at either **end** are dropped: no menu yet, or none today, is no data, not zero demand (D38); one inside the range counts as 0. The forecast then counts its steps from the series' last day, so the target dates stay right.
- **Target (decisions D5, D45):** we forecast the **total**: menus change every day, so a dish's series has gaps on the days it is not served, and SSA needs a continuous series. **Per dish (D45)**, each day's total is split over that day's published menu by the dishes' **weights**: a dish's weight is the mean, over the history days it was on a menu with demand, of its share of that day's demand times the number of dishes on that menu (1.0 = an average dish; a dish nobody wanted on such a menu counts 0; a dish never served weighs 1.0). A dish's demand is its counted portions plus the portions it turned away sold out (D47, R19), so a dish that sold out is not weighed by what there was of it. The split rounds by the largest remainder, so the dishes add up to the day's portions; the bounds are split the same way. `DishShares` (Forecasting) does the arithmetic; `IDishDemandSource` reads each menu's dishes with their counted portions over the same D6 query and their portions turned away (`DemandQueries.TurnedAway`).
- **Working days only:** weekends and public holidays are not part of the series, so the weekly pattern has period **5**, not 7. A `WorkingDayCalendar` (configurable holiday list, owned by M2) maps forecast steps 1..5 to real dates.
- **Synthetic data first:** the Seed tool (`tools/CampusCanteen.Seed`, Sprint 4) writes 26 weeks of orders ending the working day before today. Demand per working day: 380 portions × a weekday shape (Monday 1.15, Tuesday 1.05, Wednesday 1.00, Thursday 0.95, Friday 0.80) × a slow trend (+0.1 % a working day) × an exam-period dip (0.65 by default in weeks 5 and 6 of the range) × noise (±6 %), from `Random(seed)`. `--exam-weeks 22,23` replaces the default dip weeks for a later held-out regime; week numbers are 1-based from the range start. If omitted, `--weeks 26 --seed 42` retains its existing synthetic behavior. Weekends and `Canteen:Holidays` are skipped, the same calendar the forecast uses (Mon 1 June 2026, Whit Monday and Children's Day, is in the list for this). It writes **through the domain**: four dishes named `"... (SYNTHETIC)"`, each with a SYNTHETIC description and allergens (D49, R21, R22), one menu a day published with that day as "today", one order per student, portions and a pickup window reserved, then about 92 % picked up, 5 % no-show and 3 % cancelled before the cutoff, with that day's instants; so every rule holds in the seeded data. Same seed on the same day, same history. Each pickup window's capacity is sized from the orders planned into it, plus a margin, like the stock, so a booking never finds its window full. **SYNTHETIC ratings** (Sprint 8 item 3, R31, D65): about 40 % of the picked-up orders are rated, a thumbs up or down for every dish on them, through `DishRating.Rate` an hour after the order's pickup window on its menu day; each dish has its own liked share (soup 0.62, schnitzel 0.84, risotto 0.71, apple pie 0.88), so the period report's *Liked* tells them apart. The ratings draw from a **second** `Random` made from the seed (`SyntheticRatings`), never the one that plans the orders, so a seed's menus and orders are exactly what they were before ratings existed and §10.6's Evaluate numbers still hold (seed 42, 26 weeks, 12 Dec 2026: all 50,116 order lines identical to a run without ratings; two runs gave the same 18,402 ratings, 75 % thumbs up). **SYNTHETIC** run (seed 42, on 11 Nov 2026): 129 working days (13 May to 10 Nov 2026), 43,796 orders (1,273 cancelled), 186 to 500 counted portions a day (48,768 in all), about 3 minutes; the same seed again gave the same history. Every generated file and every README number based on it is marked **SYNTHETIC**.

## 10.4 Model

`ForecastBySsa` from `Microsoft.ML.TimeSeries`. Its key parameters are `windowSize` (L, the trajectory-matrix window), `seriesLength` (N, the buffer kept for modelling), `trainSize` (how much of the series is used for training) and `horizon` (values to forecast), plus `confidenceLevel` (default 0.95) with lower/upper bound columns for the interval.

Parameters, as Spike A ([§16](16-verify-before-building.md)) settled them:

| Parameter | Value | Why |
| --- | --- | --- |
| `windowSize` | **10** | two working weeks. With 5 (one week, the period itself) SSA forecast a flat line on the SYNTHETIC history and missed the weekday pattern; with 10 it followed it (Monday high, Friday low) |
| `seriesLength` | 60 | six windows of buffer; it must be greater than `windowSize` |
| `trainSize` | the real history length | ML.NET refuses `trainSize` ≤ 2 × `windowSize` ("The input size for training should be greater than twice the window size"), so **at least 21 working days** for a window of 10 |
| `horizon` | 5 | the brief asks for the next 5 working days |
| `confidenceLevel` | 0.95 | interval returned to the manager |

`Ai:WindowSize`, `Ai:SeriesLength` and `Ai:Rank` configure the API's SSA variant (defaults: `10`, `60` and `null`, meaning automatic rank). The window must be at least 2, the series length must exceed the window, and a specified rank must be from 1 to the window minus 1 (ML.NET's own limit; with a rank the forecaster asks ML.NET for its `Fixed` rank selection, which alone honours it). `Ai:HistoryWorkingDays` must provide at least `2 × windowSize + 1` working days. The model name includes all three variant parameters, for example `ssa-w10-s60-rauto` or `ssa-w7-s28-r3`. The series length has no effect on our forecasts, since nothing is fed to the model after training (D36). The Sprint 5 sweep left these defaults unchanged and kept `Ai:Provider = Baseline` (D44; §10.6).

**Check the real history, not the parameter.** ML.NET validates only the `trainSize` it is given, not the rows it receives: with `trainSize` 130 and only 5–20 real days it trains without an error and then forecasts **0 portions with a zero-width interval**. The forecaster therefore counts the real series itself and serves the baseline when it has fewer than 2 × `windowSize` + 1 days (D35).

**Window 10 is not enough on its own.** Spike A saw a window of 10 follow the weekly pattern. On the seed-42 SYNTHETIC history of 11 Nov 2026 (trend, exam dip, noise), the same parameters with ML.NET's automatic rank forecast an almost flat line, and lost to the baseline (§10.6, run 1). On a clean weekly shape they do follow it (`SsaDemandForecasterTests`).

## 10.5 Response

```json
{
  "mode": "ml",
  "model": "ssa-w10-s60-rauto",
  "generatedAtUtc": "2026-12-07T08:12:00Z",
  "historyFrom": "2026-06-15",
  "historyTo": "2026-12-04",
  "historyDays": 125,
  "days": [
    {
      "date": "2026-12-08", "portions": 412, "lower": 371, "upper": 455,
      "dishes": [
        { "menuItemId": "0199…", "name": "Apple pie", "portions": 89, "lower": 78, "upper": 99 },
        { "menuItemId": "0199…", "name": "Tomato soup", "portions": 172, "lower": 155, "upper": 190 },
        { "menuItemId": "0199…", "name": "Vegetable risotto", "portions": 151, "lower": 138, "upper": 166 }
      ]
    },
    { "date": "2026-12-09", "portions": 398, "lower": 352, "upper": 447, "dishes": [] }
  ],
  "dishWeights": [
    { "menuItemId": "0199…", "name": "Apple pie", "weight": 0.61, "daysServed": 125 },
    { "menuItemId": "0199…", "name": "Green salad", "weight": 1.0, "daysServed": 0 }
  ],
  "note": "Suggestion only. Stock is never changed automatically."
}
```

`mode` is `"ml"` (SSA), `"baseline"` (the seasonal naive, also when SSA falls back) or `"fake"` (tests); `model` names the forecaster that answered. The history is the working days that fed it, ending at the last finished working day. Portions are rounded **up**; the lower bound is **clipped at 0** (SSA intervals can go negative). `dishes` (D45) is the day's published menu by name, each dish with its share of the day: its portions add up to the day's, its bounds stay around its portions; empty while no menu is published. `dishWeights` lists every active dish by name with its weight (2 decimals) and `daysServed`, the history days with orders it rests on (0: never served, weight 1.0), so a menu not yet published can be split too. `days` outside 1..10 is `400 Forecast.InvalidDays`; fewer than 5 working days of history (not even the baseline can answer) is `422 Forecast.NotEnoughHistory`. When SSA cannot answer (fewer than `2 × windowSize + 1` working days, 20 or fewer with the default window, or `Forecast.ModelUnavailable`: ML.NET's native code would not load), the baseline answers with `"mode": "baseline"` and the forecast log keeps SSA's error code as the fallback reason; `Forecast.ModelUnavailable` is never an HTTP answer.

**Ratings beside the forecast (Sprint 8 item 4).** The Forecast page's *Per dish* shows each dish's liked share over the last 30 days (route 30, R31) next to its name. It is a display only: the forecast reads no rating, its numbers and its response are unchanged (R10).

## 10.6 Evaluation (not a unit test)

- **Baseline:** seasonal naive, "the same weekday last week".
- **Method:** rolling-origin backtest over the last 6 weeks: train on everything before Monday, forecast Monday–Friday, compare with actuals; repeat for each week.
- **Metric:** MAE (portions/day), also reported per weekday.
- **Acceptance (D73, since Sprint 9):** a candidate (SSA, the seasonal median, or any model added later) is served only if its overall MAE is lower than the baseline's over the last 20 weeks on **both** SYNTHETIC seeds (42, and 99 with the exam dip in weeks 22–23). If none is, the API serves the baseline and we document why. **That is a valid result, and the lesson.**

| Run | Data | Model MAE | Baseline MAE | Winner | Notes |
| --- | --- | --- | --- | --- | --- |
| 1 · 11 Nov 2026, `ssa-w10` (window 10, series 60, ML.NET's automatic rank) | SYNTHETIC, seed 42: 129 working days (13 May to 10 Nov 2026); the last 6 weeks, 27 forecast days | **39.5** | **17.4** | Baseline | SSA forecast an almost flat line (about 424 a day): it smoothed the weekday pattern away. The API kept `Ai:Provider = Baseline`; the Sprint 5 sweep is below |
| 2 · 20 Dec 2026, the best of 20 SSA variants per seed (windows 5, 7, 10, 14 × automatic rank and ranks 1 to 4, series 60) | SYNTHETIC, seeds 42 and 99: 128 working days each (22 Jun to 18 Dec 2026); the last 20 weeks, 98 forecast days | **36.7** (seed 42, `ssa-w10-s60-rauto`) · **30.2** (seed 99, `ssa-w7-s60-r4`) | **24.7** · **28.2** | Baseline | The backtest over 20 weeks instead of 6 (Sprint 9 item 3's evidence); details below. `Ai:Provider` stays `Baseline`; which model is served is D73's |
| 3 · 20 Dec 2026, D73's three candidates: the SSA variants of run 2, the seasonal median of 2, 3, 4 and 5 weeks, the baseline | The same two databases as run 2 | Best median **23.1** (seed 42, `seasonal-median-5`) · **32.1** (seed 99, `seasonal-median-5`) | **24.7** · **28.2** | Baseline | The median beats the baseline on seed 42 only, by 1.6, and loses on seed 99 by 3.9: under D73's rule (both seeds) nothing replaces the baseline. Details below |

**Tuning sweep (24 Nov 2026, SYNTHETIC; item 3, by M5, rank re-run by M1).** Two databases of 129 working days each (26 May to 23 Nov 2026); each backtest covers the last six weeks (26 forecast days). Seed 42 keeps the default exam dip in weeks 5 and 6; seed 99 moves the dip (factor 0.65) to weeks 22 and 23, a regime change inside the evaluated range. Each variant is fitted with windows 5, 7, 10 and 14, series lengths 28 and 60, and ML.NET's automatic rank or ranks 1 to 4.

- **Series length changes nothing here:** both lengths gave the same MAE for every window and rank. ML.NET uses it as the buffer for observations fed in after training, and we never feed any: SSA is fitted on the whole history at every request (D36).
- **The rank needs ML.NET's `Fixed` selection:** with its default (`Exact`) ML.NET ignores the given rank, so M5's first sweep gave ranks 2 to 5 the automatic rank's numbers. `SsaDemandForecaster` now passes `Fixed` with a rank (a test proves a rank changes the forecast), and a rank must be below the window, as ML.NET requires. The table below is the re-run.

| Seed (SYNTHETIC) | Window | Automatic rank | Rank 1 | Rank 2 | Rank 3 | Rank 4 | Baseline |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 42, dip in weeks 5–6 | 5 | 48.6 | 41.7 | 86.5 | 95.3 | 114.2 | **19.3** |
| | 7 | 36.3 | 44.7 | 35.7 | 25.1 | 24.3 | **19.3** |
| | 10 | 20.6 | 41.2 | 45.2 | 33.8 | 39.0 | **19.3** |
| | 14 | 21.6 | 41.8 | 37.8 | 33.9 | 33.0 | **19.3** |
| 99, dip in weeks 22–23 | 5 | 116.4 | 74.6 | 93.1 | 82.5 | 237.6 | **64.0** |
| | 7 | 78.8 | 83.2 | 78.5 | 73.5 | 73.4 | **64.0** |
| | 10 | 93.3 | 88.5 | 95.7 | 87.9 | 85.2 | **64.0** |
| | 14 | 88.1 | 92.5 | 95.2 | 92.8 | 92.8 | **64.0** |

MAE in portions a day, lower is better. By weekday (Monday to Friday), the best variant of each seed against the baseline: seed 42, `ssa-w10-s60-rauto` 27.8, 14.4, 18.6, 22.0, 18.6 vs 12.8, 20.0, 24.0, 21.2, 19.8 (SSA wins Tuesday and Wednesday, loses Monday by most); seed 99, `ssa-w7-s60-r4` 70.8, 87.4, 74.8, 76.2, 58.4 vs 71.3, 69.8, 63.8, 64.4, 49.4.

**Reproduce (PowerShell from the repository root; each seed about 3 minutes, each sweep under a minute):**

```powershell
dotnet run --project tools/CampusCanteen.Seed -- --weeks 26 --seed 42 --db "$env:TEMP\campus-canteen-ssa-seed42.db"
dotnet run --project tools/CampusCanteen.Seed -- --weeks 26 --seed 99 --exam-weeks 22,23 --db "$env:TEMP\campus-canteen-ssa-seed99-exam22-23.db"
dotnet run --project tools/CampusCanteen.Evaluate -- --weeks 6 --windows 5,7,10,14 --series-lengths 28,60 --ranks auto,1,2,3,4 --db "$env:TEMP\campus-canteen-ssa-seed42.db"
dotnet run --project tools/CampusCanteen.Evaluate -- --weeks 6 --windows 5,7,10,14 --series-lengths 28,60 --ranks auto,1,2,3,4 --db "$env:TEMP\campus-canteen-ssa-seed99-exam22-23.db"
```

The history ends the working day before the seed runs, so another day gives other dates and slightly other numbers.

**Decision from the sweep (D44):** no variant beats the seasonal-naive baseline on either seed. The closest are `ssa-w10-s60-rauto` on seed 42 (20.6 vs 19.3) and `ssa-w7-s60-r4` on seed 99 (73.4 vs 64.0). The API keeps `Ai:Provider = Baseline` and the defaults (window 10, series 60, automatic rank). These are SYNTHETIC results, not a claim about real canteen demand: the generator's demand is a weekly shape times noise, which "the same weekday last week" captures by construction.

**Longer backtest (20 Dec 2026, SYNTHETIC; Sprint 9 item 3's evidence, by M5).** The same sweep as above over the last **20** weeks (the Evaluate tool's most) instead of 6, on two new databases of 26 weeks: 128 working days each (22 Jun to 18 Dec 2026), 98 forecast days. Seed 42 keeps the exam dip in weeks 5 and 6, just before the first evaluated week; seed 99 has it in weeks 22 and 23 (16 to 27 Nov), inside the range. Series length was not swept again (60 only), since it changed nothing above.

| Seed (SYNTHETIC) | Best SSA | Default SSA (`ssa-w10-s60-rauto`) | Baseline |
| --- | ---: | ---: | ---: |
| 42, dip in weeks 5–6 | 36.7 (`ssa-w10-s60-rauto`) | 36.7 | **24.7** |
| 99, dip in weeks 22–23 | 30.2 (`ssa-w7-s60-r4`) | 41.7 | **28.2** |

- **The baseline still wins on both seeds.** Over 20 weeks the gap grows on seed 42 (20.6 against 19.3 over 6 weeks) and narrows on seed 99 (73.4 against 64.0); the databases differ (other dates, seeded on another day), so the two sweeps are compared by their verdicts, not their numbers. By weekday (Monday to Friday): seed 42, `ssa-w10-s60-rauto` 39.1, 46.8, 33.3, 31.5, 33.5 vs 27.1, 31.3, 21.3, 22.9, 21.1; seed 99, `ssa-w7-s60-r4` 42.7, 32.7, 29.8, 26.9, 19.4 vs 38.6, 33.9, 29.4, 21.4, 18.4 (SSA wins only Tuesday on seed 99, by one portion).
- **Where the baseline fails is a change of level.** It copies the last week, so the week after a dip starts or ends is off by the dip: seed 42's first evaluated week (3 Aug, right after the dip) by 141.6 a day; seed 99's first dip week (16 Nov) by 143.8, and the two weeks after it by 92.0 and 95.2 (the week of 30 Nov has three working days, so the last five working days still reach into the dip). SSA is as far off in those weeks (seed 42: 148.2; seed 99: 147.0, 94.0, 103.0 for the best variant) and recovers later: with the default settings, seed 99's last week is off by 187.2 against the baseline's 15.6.
- **SSA's best settings are not stable:** the best variant differs per seed, and a poor rank is two to five times the baseline's error (seed 42, `ssa-w5-s60-r4`: 144.0).
- **For D73 (M1's decision, not made here):** on this evidence SSA should not be served. A third seasonal model has room only where the baseline fails, a short change of level: one that looks at more than one past week of the same weekday (a median of the last three or four, say) would not copy a one-week dip. A suggestion for the decision, untested.

Reproduce (PowerShell from the repository root; each seed about 3 minutes, each sweep a few minutes):

```powershell
dotnet run --project tools/CampusCanteen.Seed -- --weeks 26 --seed 42 --db "$env:TEMP\campus-canteen-eval-seed42.db"
dotnet run --project tools/CampusCanteen.Seed -- --weeks 26 --seed 99 --exam-weeks 22,23 --db "$env:TEMP\campus-canteen-eval-seed99.db"
dotnet run --project tools/CampusCanteen.Evaluate -- --weeks 20 --windows 5,7,10,14 --series-lengths 60 --ranks auto,1,2,3,4 --db "$env:TEMP\campus-canteen-eval-seed42.db"
dotnet run --project tools/CampusCanteen.Evaluate -- --weeks 20 --windows 5,7,10,14 --series-lengths 60 --ranks auto,1,2,3,4 --db "$env:TEMP\campus-canteen-eval-seed99.db"
```

**Three candidates (run 3, 20 Dec 2026, SYNTHETIC; Sprint 9 item 3, D73, by M5).** D73 adds a third model to the comparison, `SeasonalMedianForecaster` (`seasonal-median-<n>`): each step is the **median** of the same weekday over the last *n* finished weeks (the mean of the middle two for an even *n*; fewer weeks while the history is shorter; at least 5 days), its likely range the lowest and highest of those values. Run 2's evidence suggested it: one week's dip or spike moves a median of three weeks or more far less than it moves "the same weekday last week". Evaluate compares it with `--median-weeks` (default 5, run 3's best; it was 3 for this run). Two databases seeded as run 2's (the same seeds on the same day, so the same history: the SSA rows match run 2 to the decimal), the last 20 weeks (98 forecast days):

| Model (SYNTHETIC) | Seed 42, dip in weeks 5–6 | Seed 99, dip in weeks 22–23 |
| --- | ---: | ---: |
| `ssa-w7-s60-rauto` | 43.6 | 32.5 |
| `ssa-w7-s60-r4` | 40.9 | 30.2 |
| `ssa-w10-s60-rauto` (the default) | 36.7 | 41.7 |
| `ssa-w10-s60-r4` | 59.5 | 36.6 |
| `seasonal-median-2` | 25.9 | 33.6 |
| `seasonal-median-3` | 31.2 | 39.6 |
| `seasonal-median-4` | 28.6 | 35.4 |
| `seasonal-median-5` (the API's candidate since 21 Dec) | **23.1** | 32.1 |
| `seasonal-naive` (the baseline) | 24.7 | **28.2** |

MAE in portions a day over the 20 weeks, lower is better; the SSA rows are run 2's, to the decimal. By weekday (Monday to Friday), the best median against the baseline: seed 42, `seasonal-median-5` 22.9, 30.2, 18.6, 20.8, 23.4 vs 27.1, 31.3, 21.3, 22.9, 21.1; seed 99, 40.7, 37.8, 30.9, 25.8, 25.9 vs 38.6, 33.9, 29.4, 21.4, 18.4.

- **The baseline stays served (D73).** The median of five weeks wins seed 42 by 1.6 portions a day and loses seed 99 by 3.9; no candidate beats the baseline on both seeds, so `Ai:Provider` stays `Baseline`.
- **Why the median loses on seed 99:** the generator's slow trend (+0.1 % a working day) and the dip's long tail. A median of several weeks lags a level that keeps moving, and after a two-week dip it reaches back into the dip for longer than the baseline does, which is right again one week later. It does what it was meant to do only where a single odd week stands among normal ones, which is not what these histories hold.
- **The API compares them too:** `GET /api/v1/menu/forecast/backtest` (route 69, §10.10) runs the same backtest on the live history and the Forecast page draws it, so the manager sees the evidence behind the forecaster served.

Reproduce (on run 2's two databases; each a few minutes):

```powershell
dotnet run --project tools/CampusCanteen.Evaluate -- --weeks 20 --windows 7,10 --series-lengths 60 --ranks auto,4 --median-weeks 2,3,4,5 --db "$env:TEMP\campus-canteen-eval-seed42.db"
dotnet run --project tools/CampusCanteen.Evaluate -- --weeks 20 --windows 7,10 --series-lengths 60 --ranks auto,4 --median-weeks 2,3,4,5 --db "$env:TEMP\campus-canteen-eval-seed99.db"
```

How to read it: MAE is the average number of portions a forecast was off by, per day; lower is better. Each week is forecast from every working day before it, as the API would have answered the weekend before. The Evaluate tool accepts one variant (`--window 7 --series 28 --rank 3`) or a Cartesian sweep (`--windows 5,7,10,14 --series-lengths 28,60 --ranks auto,1,2,3,4`; a rank must be below every window swept). It always compares variants with the seasonal median (`--median-weeks 3` by default, or a list of distinct weeks from 1 to 10, D73) and the seasonal-naive baseline on the same forecast weeks; its table reports overall and weekday MAE, then a verdict for every SSA variant, then the portions turned away sold out (R19) from the first evaluated week on, and on how many days: the actuals leave them out (D47), so a week with many is read with that in mind. The SYNTHETIC history has none (the Seed tool sizes stock from the orders it plans).

## 10.7 Pitfalls we have already identified

| Pitfall | What we do about it |
| --- | --- |
| Synthetic data teaches the model the rule that generated it | Say it explicitly in the results; also evaluate on a seed with a regime change (exam weeks) the generator did not use for training |
| Censored demand: when a dish sells out, "sold" < "wanted" | Counted (D47, R19): `PlaceOrder`'s `SoldOut` refusals, once per student, dish and day, shown in the day report, added to a dish's portions in its D45 weight, and printed by the Evaluate tool beside its table. The daily series (D6) stays portions served. The count is a **lower bound**: the student UI already blocks a sold-out dish, so the API refuses only stale pages and races; students who saw *Sold out* and chose something else are not counted |
| Calendar days vs working days | Series contains working days only; calendar maps steps to dates |
| Holidays and semester breaks break the pattern | Holiday list in config; exam/break weeks marked in the synthetic data |
| Negative or fractional forecasts | Clip at 0, round up |
| Stale model | None: SSA is fitted on the current series in every request (D36), so a forecast always starts from the latest finished working day; `historyTo` in the response shows which |
| The time-series engine is stateful | Nothing is kept between requests: each one fits its own model and creates its own prediction engine, never fed new observations |
| Too short a history forecasts zeros silently (Spike A) | The SSA forecaster counts the real series and returns `NotEnoughHistory` itself at 20 days or fewer, before ML.NET runs (D35) |

## 10.8 Forecast log (D37)

Our teacher asked, informally and optionally (for a paper he may write), for a record of the AI's requests, response times, models and the machines that ran them. We provide what the forecast already has, and nothing more: one row per forecast request in the `ForecastLogs` table. Each row holds the time, the request (`days`, the history range and length), the forecaster configured and the one that answered (with the fallback reason), the outcome, the total and model times (from `TimeProvider`), the forecast portions, and the machine (a label we choose, OS, architecture, CPU, cores, memory, .NET version). It is telemetry: written outside the unit of work, so the query still changes no menu, stock or order (R10), and a failed write never fails the forecast. The input is daily counts, no personal data. The administrator downloads it as CSV (Sprint 6, D51): `GET /api/v1/forecast/logs?from=&to=` (§7) answers the rows of those canteen-local days, oldest first, one column per field named as in the table (times in UTC, `yyyy-MM-ddTHH:mm:ss.fffZ`), in the format of the UI's other exports (UTF-8 with a byte-order mark, RFC 4180, CRLF; `Api/Common/Csv.cs` mirrors the frontend's `core/export/csv.ts`). The administrator's page offers it as *Forecast log* (§8.5, EX2), the last 30 days by default.

## 10.9 Forecast accuracy (D52, FA1)

The manager can call `GET /api/v1/menu/forecast/accuracy?days=10`; it is not mapped on the brief's `/api` alias. `days` defaults to 10 and accepts 5–20. The handler reuses `IDemandSeriesSource`, `ForecastPlan.Series`, the canteen's working-day calendar and the configured forecaster (with the seasonal-naive fallback). The history is the same D6 series as the forecast: working days only, zeroes retained for no-order days inside the range. It scores the latest requested **finished working days with orders**. For each scored day, the forecast is made from the history strictly before that day: the backtest is one working day ahead, not one forecast for a whole week.

The response names the forecaster that answered (`model`), gives `forecastMae` and `forecastMape` for it, `baselineMae` and `baselineMape` for the seasonal-naive baseline, and one `days` row per scored date (`date`, `ordered`, `forecast`, `baseline`):

```json
{
  "model": "seasonal-naive",
  "forecastMae": 12.4,
  "forecastMape": 8.7,
  "baselineMae": 12.4,
  "baselineMape": 8.7,
  "days": [
    { "date": "2026-11-26", "ordered": 410, "forecast": 398, "baseline": 398 }
  ]
}
```

MAE is the mean absolute difference in portions. MAPE is the mean absolute percentage error, `abs(forecast - ordered) / ordered × 100`; zero-ordered days are omitted from its denominator. A request outside 5–20 returns `400 Forecast.InvalidAccuracyDays`; too few scored days or insufficient history for the one-day-ahead baseline returns `422 Forecast.NotEnoughHistory`. The query is read-only: it neither changes business state nor adds a `ForecastLogs` row (R10). Evaluate and the API call the same `Backtest` implementation; Evaluate keeps its weekly rolling-origin windows and its printed output (§10.6).

## 10.10 Comparing the forecasters on past weeks (D73, Sprint 9 item 3)

The manager can call `GET /api/v1/menu/forecast/backtest?weeks=6` (route 69, UC-46); it is not mapped on the brief's `/api` alias. `weeks` defaults to 6 and accepts 1–20. The handler reads the same D6 series as the forecast (`IDemandSeriesSource`, `ForecastPlan.Series`, the working-day calendar) and runs Evaluate's weekly backtest (`Backtest.Run`) for every **candidate**: the forecaster `Ai:Provider` serves, SSA with the API's settings (`Ai:WindowSize`, `Ai:SeriesLength`, `Ai:Rank`), the seasonal median of 5 weeks and the seasonal-naive baseline, each once by name (`BacktestCandidates`, a DI singleton). `BacktestComparison.Of` keeps the candidates that forecast anything and only the weeks **every one of them** forecast, so all are scored on the same days, then gives each its MAE over those weeks and per week:

```json
{
  "served": "seasonal-naive",
  "models": [
    { "model": "seasonal-naive", "mae": 24.7 },
    { "model": "ssa-w10-s60-rauto", "mae": 36.7 },
    { "model": "seasonal-median-5", "mae": 23.1 }
  ],
  "weeks": [
    { "weekOf": "2026-12-14", "days": 5, "errors": [
      { "model": "seasonal-naive", "mae": 18.6 }, { "model": "ssa-w10-s60-rauto", "mae": 66 }, { "model": "seasonal-median-5", "mae": 56.4 } ] }
  ]
}
```

The served forecaster comes first, `weeks` oldest first and each week's `errors` in the models' order. The errors are unrounded. A request outside 1–20 returns `400 Forecast.InvalidBacktestWeeks`; fewer than 10 working days of history, or no week every candidate forecast, returns `422 Forecast.NotEnoughHistory`. The query is read-only and writes no `ForecastLogs` row (R10). On the SYNTHETIC seed 42, `weeks=20` gave the numbers of §10.6 run 3 for the three models the API compares (24.7, 36.7, 23.1; re-run by M1 on 21 Dec, after the median's default became 5 weeks, on a seed 42 database seeded that day, which held the same 128 working days and gave run 3's numbers to the decimal).

It shows the evidence; it does not decide. Which forecaster is served is D73's rule over Evaluate's 20 weeks on two seeds (§10.6), so a few weeks in which another candidate missed less change nothing, and the Forecast page says so (§8.5). The comparison is on the **daily total**: the per-dish split (D45) shares out whichever total is served, so it follows the choice instead of making one.
