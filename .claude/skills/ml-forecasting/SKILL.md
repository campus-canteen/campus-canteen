---
name: ml-forecasting
description: Builds and changes the CampusCanteen AI module, GetDemandForecast (ML.NET SSA time series), as the brief asks - the CampusCanteen.Forecasting project (IDemandForecaster port, SSA fitted on the current daily series at every request, the seasonal-naive baseline and its fallback, the fake for tests), the working-day calendar and forecast plan, the daily demand series over the D6 query, the forecast endpoint and its response, the ForecastLogs telemetry table, and the Seed (SYNTHETIC history) and Evaluate (model vs baseline) tools. Use for any work on demand forecasting, its series, calendar, fallback, log, seeding or evaluation.
---

# ml-forecasting: the next working days' portions, from fresh data

The brief's question: *"how many portions should the kitchen plan for each of the next 5 working days?"* (README §10.1). The answer is a **suggestion**: it never changes stock or menus (R10). The model is ML.NET's `ForecastBySsa`, **fitted on the current daily series inside every request** (about 1 ms, Spike A): there is no Train tool and no model file, so a forecast is never stale (D36).

## Context (read this instead of exploring)

- **Brief (binding):** SSA on portions sold per day (total first, D5); the next 5 working days with a confidence interval; `GET /api/menu/forecast?days=5`; history from the same counting as `GetDailyReport`; a seed script with SYNTHETIC weeks; evaluation = MAE against "the same weekday last week", and a model that cannot beat it is not served. Swappable port: `Ai:Provider` = `MlNet` | `Baseline` | `Fake`; the fake is deterministic; tests never touch ML.NET.
- **Spike A (README §10.4, §16, D35):** `Microsoft.ML` + `Microsoft.ML.TimeSeries` **5.0.1** ran on .NET 10; since D50, **6.0.0** on .NET 11, with the same results to the decimal. `windowSize` **10** (5 forecast flat), `seriesLength` 60, `trainSize` = the real series length, `horizon` = the steps asked, `confidenceLevel` 0.95. ML.NET refuses `trainSize` ≤ 2 × `windowSize` but checks the **parameter, not the data**: a real series of 20 days or fewer with a larger `trainSize` "trains" and forecasts zeros. MKL is x64 only, and on Linux its `libMklImports.so` also needs Intel's OpenMP runtime `libiomp5.so`, which ML.NET does not ship (6.0.0 neither): `CampusCanteen.Forecasting.csproj` copies it from the NuGet package `intelopenmp.devel.linux` into `runtimes/linux-x64/native/`, next to MKL (D40). **Never remove that copy**: without it SSA cannot load on Linux (CI included) and the forecast quietly serves the baseline. A Linux load failure shows as `Forecast.ModelUnavailable`; read the `.so`'s dependencies (`NEEDED`, `RPATH`) before guessing.
- **Sprint 5 item 3 (D44):** SSA uses immutable `SsaOptions` (window 10, series length 60, automatic rank and confidence 0.95 by default). The API binds `Ai:WindowSize`, `Ai:SeriesLength` and nullable `Ai:Rank`, validates their ML.NET constraints plus `Ai:HistoryWorkingDays >= 2 × WindowSize + 1`, then passes them to the forecaster. `MinimumHistory` follows the configured window. Every SSA name identifies the variant (`ssa-w10-s60-rauto`, or e.g. `ssa-w7-s28-r3`); the Rule 5 `ssa-w10` example is shorthand for the default. **ML.NET ignores `rank` unless `rankSelectionMethod` is `Fixed`** (its default `Exact` picks its own rank), so `FitAndPredict` passes `Fixed` with a rank and `Exact` without; with `Fixed` the rank must be in `[1, windowSize)`, which both `AiOptions` and Evaluate enforce. `SsaDemandForecasterTests` proves a rank changes the forecast: any new SSA setting gets such a test, since ML.NET accepts settings it then ignores. `seriesLength` changes nothing in our use (only observations fed after training use it, and D36 feeds none). The older `ssa-w10` Name example in rule 5 is shorthand only; actual names identify window, series length and rank.
- **What exists:** `Persistence/Queries/DemandQueries.CountedLines` (D6: every line of a non-cancelled order, with its `MenuDate`, the start of every portion count); `CanteenClock` (`Today`, `IsPastCutoff(date)`, `UtcNow`) and `CanteenOptions` in `src/CampusCanteen.Api/Common/`; the `Canteen:Holidays` list in `appsettings.json` (bound as `CanteenOptions.Holidays`); route groups and error mapping as in the `cqrs` skill.
- **Exists (Sprint 4; SSA settings made configurable in Sprint 5 item 3; forecast accuracy in Sprint 6 FA1):** `src/CampusCanteen.Forecasting/` (references `CampusCanteen.Domain`, for `Result`/`Error`, and `Microsoft.ML` / `Microsoft.ML.TimeSeries` 6.0.0, D50): `DemandDay`, `IDemandSeriesSource`, `WorkingDayCalendar`, `ForecastPlan` (`For`, `Series`, `Steps`) and `DemandSeries` (`From`, `To`, `Values`), `IDemandForecaster` and `StepForecast`, `SeasonalNaiveForecaster`, `FakeDemandForecaster`, immutable `SsaOptions`, `SsaDemandForecaster` (+ `SeriesPoint`, `SsaPrediction`), `Backtest` (`BacktestPeriod`, `Prediction`, `BacktestFailure`, `BacktestResult`; weekly periods for Evaluate and one-day periods for D52), `BacktestComparison` (D73: `Of(results)` keeps the candidates that forecast anything and only the weeks every one forecast, overall and weekly MAE; `ForecasterError`, `ComparedWeek`), `SeasonalMedianForecaster` (D73: `seasonal-median-<n>`, the median of the same weekday over the last *n* finished weeks, default 5 (run 3's best), fewer while the history is short, at least 5 days; lower and upper the lowest and highest), `ForecastErrors` (`InvalidDays`, `InvalidAccuracyDays`, `NotEnoughHistory`, `ModelUnavailable`, `MaxDays`), `ForecastLogEntry`, `IForecastLog` and `IForecastLogReader` (Sprint 6), `HostInfo`; `Features/Forecast/` (`ForecastHandlers` with `Ai:Provider` = `Baseline` | `Fake` | `MlNet`, `ForecastEndpoints` for the forecast on `/api/v1` and the brief's `/api`, `GetForecastAccuracy/` at `/api/v1/menu/forecast/accuracy` only, `GetForecastBacktest/` at `/api/v1/menu/forecast/backtest` only (route 69, D73: the served forecaster, `BacktestCandidates` (SSA from `AiOptions` and the median of 5) and the baseline, each once by name; weeks 1..20, `ForecastErrors.InvalidBacktestWeeks` and `MaxBacktestWeeks`), and `GetForecastLog/` at `/api/v1` only); `EfDemandSeriesSource` and `EfForecastLog` + `ForecastLogConfiguration` in Infrastructure; `AiOptions` (including validated SSA settings), `CanteenOptions.Holidays`, `CanteenClock.GetTimestamp`/`ElapsedSince` in `Api/Common`; `tests/CampusCanteen.Forecasting.Tests` (including the shared backtest), accuracy handler/endpoint tests, `FakeDemandSeriesSource` and `FakeForecastLog` in `Api.Tests/Fakes`; `tools/CampusCanteen.Seed/` (`Program`, `SeedOptions`, `SeedCalendar` from the API's `appsettings.json`, `SyntheticDemand`, `SyntheticRatings` (Sprint 8, S1), `Seeder`; and `--dev-accounts` (D69, F8): `DevAccounts`, `DevAccountsOptions`, `DevAccountsCommand` write this machine's development credentials, `.dev-accounts.json` and Newman's globals, tested in `DevAccountsTests`), in `CampusCanteen.slnx` under `/tools/`. `tools/CampusCanteen.Evaluate/` (`Program`, `EvaluateOptions`, `Report`; uses the shared `Backtest`), in `CampusCanteen.slnx` under `/tools/`. Sprint 5 adds `tests/CampusCanteen.Tools.Tests` for Seed/Evaluate options and synthetic regimes (Sprint 8 S1 adds `SyntheticRatingsTests` and `SeederRatingsTests`, which seed one week into a temporary SQLite file); Seed accepts `--exam-weeks` (1-based, overrides weeks 5–6), and Evaluate accepts scalar `--window` / `--series` / `--rank` or Cartesian sweeps `--windows` / `--series-lengths` / `--ranks` (including `auto`). Never a Train tool or a model file: SSA is always fitted on fresh data (D36). Evaluate also prints the portions turned away sold out (R19, D47) in its weeks, read through `IDishDemandSource`; the series itself never includes them.
- **Exists (Sprint 5, D45, the per-dish split):** `IDishDemandSource` (+ `MenuDish` with `TurnedAway` and `Demand` = portions + turned away, D47, `DishInfo`) and `DishShares` (weights from `Demand`) (+ `DishWeight`; `From`, `WeightOf`, `Split`) in `CampusCanteen.Forecasting`; `ForecastDishes` in `GetDemandForecast/`; `EfDishDemandSource` in Infrastructure `Persistence/Queries/`; `FakeDishDemandSource` in `Api.Tests/Fakes`; `DishSharesTests`.
- **README:** §8.3 (the port), §8.4 (project dependencies), §10 (data, model, response, evaluation, pitfalls, forecast log), §15 (D5, D6, D35, D36, D37, D44, D45), §17 (seed, evaluate).
- **Other skills it works with:** `cqrs` (the slice), `efcore-sqlite-repositories` (the series source, the log table), `unit-testing` / `integration-testing` / `postman-newman` (tests), `angular-frontend` (the publisher workspace shows the forecast: `ForecastApiService`, `DemandForecastComponent`; a change to the response changes its model in the same PR).
- **Don't open:** `frontend/`, `coverage/`, `bin/`, `obj/`.

## When to use

- Anything under `src/CampusCanteen.Forecasting/`, `Features/Forecast/`, `tools/CampusCanteen.Seed/` or `tools/CampusCanteen.Evaluate/`.
- A change to how demand is counted for the forecast, to the calendar, the fallback, the response or the forecast log.

## Layout

```text
src/CampusCanteen.Forecasting/
  DemandDay.cs                 record DemandDay(DateOnly Date, int Portions)
  IDemandSeriesSource.cs       the daily totals of a date range (port; Infrastructure implements it)
  IDishDemandSource.cs         each menu's dishes with their counted portions, and the dishes (port, D45)
  DishShares.cs                dish weights from the history's menus; a day split over its menu (D45)
  WorkingDayCalendar.cs        weekends and the configured holidays out; next / previous working day
  ForecastPlan.cs              from the canteen's today: the history range, the target days, the steps to forecast
  Backtest.cs                  shared rolling-origin backtest: weekly Evaluate and one-day accuracy (D52)
  IDemandForecaster.cs         Result<StepForecast[]> Forecast(IReadOnlyList<int> history, int steps)
  SsaDemandForecaster.cs       ForecastBySsa fitted per call (D36)
  SeasonalNaiveForecaster.cs   the same weekday last week (baseline and fallback)
  FakeDemandForecaster.cs      100 + 10 × step (tests, Ai:Provider = Fake)
  ForecastErrors.cs, HostInfo.cs (the machine, for the log), IForecastLog.cs, ForecastLogEntry.cs
src/CampusCanteen.Api/Features/Forecast/GetDemandForecast/   endpoint, request, query, handler, response (cqrs skill)
src/CampusCanteen.Infrastructure/Persistence/
  Queries/EfDemandSeriesSource.cs   over DemandQueries.CountedLines, summed per MenuDate in SQL
  Queries/EfForecastLogReader.cs     the log's rows of a UTC range, oldest first (the CSV download, D51)
  EfForecastLog.cs, Configurations/ForecastLogConfiguration.cs
tools/CampusCanteen.Seed/, tools/CampusCanteen.Evaluate/      console apps (net11.0; Evaluate uses shared Backtest)
tests/CampusCanteen.Forecasting.Tests/                        calendar, plan, forecasters, shared Backtest
```

## Rules

**The series (D5, D6)**
1. One value per **working day**: the total portions of that day's non-cancelled orders (`Placed`, `PickedUp`, `NoShow`), from `DemandQueries.CountedLines`, summed in SQL (`GroupBy(MenuDate)`), so the forecast counts exactly as `GetDailyReport` does. Never a second counting rule.
2. Working days only (period 5): `WorkingDayCalendar` skips Saturday, Sunday and `Canteen:Holidays`. Working days without orders at **either end** of the history range are dropped (no menu yet, or none today: "no data", not "no demand", D38); one inside the range is **0**. Steps are then counted from the series' own last day (`ForecastPlan.Steps(series, calendar)`), never from the plan's `HistoryTo`.
3. The history ends at the **last finished working day**: today when today's cutoff has passed (its orders are final), otherwise the working day before. It goes back at most `Ai:HistoryWorkingDays` working days (default 130, 26 weeks).

**The plan (pure, no clock)**
4. `ForecastPlan.For(today, todayClosed, days, historyWorkingDays, calendar)` returns the history range and the **target days** (the next `days` working days **after today**); `Steps(series, calendar)` = the working days from after the series' last day to the last target. A forecaster forecasts that many and the response keeps the last `days` (an unfinished today is forecast, never shown). All of it is calendar arithmetic on `DateOnly`; the handler passes `CanteenClock.Today` and `IsPastCutoff(Today)`. Never `DateTime.Now` anywhere, tools included.

**The forecasters**
5. `IDemandForecaster.Forecast(history, steps)` returns `Result<StepForecast[]>` (portions, lower, upper per step); expected failures are `ForecastErrors`, never exceptions. Each forecaster has a `Name` used in the response and the log: `ssa-w10`, `seasonal-naive`, `fake`.
6. **`SsaDemandForecaster` (D35, D36):** fits `ForecastBySsa` on the history **in the call**, with `trainSize = history.Count`. When `history.Count` ≤ 2 × `windowSize` it returns `ForecastErrors.NotEnoughHistory` **before** calling ML.NET (never trust ML.NET's own check). A new seeded `MLContext` **per call** (the forecaster is a DI singleton, so one per instance would be shared by concurrent requests) and a new prediction engine per call, never kept, never fed new observations. A failure to **load** ML.NET's native code (an ARM64 machine without MKL: `DllNotFoundException`, `EntryPointNotFoundException`, `TypeInitializationException`, `BadImageFormatException`) is caught **here, once**, and returned as `ForecastErrors.ModelUnavailable`: the forecaster's only `catch` (the module has one other, `HostInfo.CpuName`, which turns an unreadable CPU name into `"unknown"` for the log); any other exception is a bug and is not caught. A comment that says how many catches exist names them all, or it goes stale. The ML.NET call sits behind a delegate an `internal` constructor replaces in tests, so that branch is tested without excluding it from coverage.
7. **`SeasonalNaiveForecaster`:** step *k* = the value of the same weekday in the last finished week (`history[n − 5 + ((k − 1) % 5)]`); its interval is the point itself (lower = upper). It needs ≥ 5 days, else `NotEnoughHistory`.
8. **`FakeDemandForecaster`:** `100 + 10 × step`, lower −10, upper +10; never fails.
9. `Ai:Provider` (`MlNet` | `Baseline` | `Fake`) picks the **primary** `IDemandForecaster` in DI. The handler always also gets `SeasonalNaiveForecaster` as the fallback. The committed `appsettings.json` serves another forecaster only once Evaluate shows it beats the baseline over 20 weeks on both SYNTHETIC seeds (D73, rule 17, README §10.6); until then it stays `Baseline`, and `Ai__Provider=MlNet` tries SSA locally. Route 69 shows the same comparison on the live history and never switches the forecaster.

**The handler (cqrs skill; a query)**
10. Order: validate `days` (1..10, else `Forecast.InvalidDays` 400) → plan → read the series → **no series at all: `Forecast.NotEnoughHistory`** before any forecaster (the fake ignores history and would answer with no dates) → primary → on failure the baseline (skipped when the primary *is* the baseline) (`mode` `"baseline"`, the primary's error code kept as the fallback reason) → on failure `Forecast.NotEnoughHistory` (422) → map to the response → write the log → return. Split into private steps to stay ≤ complexity 10.
11. **Response (README §10.5):** `mode` (`"ml"` for SSA, `"baseline"`, `"fake"`), `model` (the forecaster's `Name`), `generatedAtUtc` (`CanteenClock.UtcNow`), `historyFrom`, `historyTo`, `historyDays`, `days[]` with `date`, `portions`, `lower`, `upper` and `dishes[]` (D45: the day's published menu by name, `menuItemId`, `name`, `portions`, `lower`, `upper`; the portions add up to the day's by the largest remainder; empty without a menu), `dishWeights[]` (every active dish by name: `menuItemId`, `name`, `weight` to 2 decimals, `daysServed`), and `note` ("Suggestion only. Stock is never changed automatically."). Portions and bounds **rounded up**, `lower` **clipped at 0**, `upper` ≥ `portions`.
12. Read-only (R10): no `IUnitOfWork`, no repository write, no menu or stock touched. The two routes, `/api/v1/menu/forecast` and the brief's `/api/menu/forecast` (D17), map the **same** endpoint method.

**The forecast log (D37: the teacher's optional request)**
13. One row per forecast request in the `ForecastLogs` table: `Id` (v7), `AtUtc`, `Days`, `HistoryFrom`, `HistoryTo`, `HistoryDays`, `Provider` (configured), `Model` and `Mode` (used), `FallbackReason`, `Outcome` (`ok` or the error code), `TotalMs` and `ModelMs` (from `CanteenClock` timestamps over `TimeProvider`, never `Stopwatch`), `Result` (the portions, comma-separated), and the machine: `HostLabel` (`Ai:HostLabel`, a name we choose, never the PC name), `Os`, `Architecture`, `Cpu`, `Cores`, `MemoryMb`, `Runtime` (`HostInfo`, read once at startup).
14. The log is **telemetry, not business state**: `IForecastLog.WriteAsync` (Infrastructure: its own `DbContext` scope and save, never the unit of work), so the query stays read-only for menus, stock and orders. A log failure is swallowed and written to `ILogger` as a warning: the forecast is still returned. The input is daily counts, no personal data, so logging it is allowed (the brief forbids logging personal text sent to a model).
15. The administrator downloads the log as CSV (Sprint 6, D51): `GetForecastLog` (`GET /api/v1/forecast/logs?from=&to=`, the `cqrs` skill's slice) over `IForecastLogReader` (`EfForecastLogReader` in `Persistence/Queries/`, `FakeForecastLogReader` in `Api.Tests/Fakes`), canteen-local days in, one column per field out, `Forecast.InvalidLogRange` for a missing, reversed or longer than 366 days range. A new log field gets its column in `GetForecastLogResponse` in the same change.

**The tools (console apps, `TimeProvider.System`, SYNTHETIC labels)**
16. **Seed (Sprint 4):** `dotnet run --project tools/CampusCanteen.Seed -- --weeks 26 --seed 42 [--db <path>]` (default: the API's `canteen.db`). It creates data **through the domain** (`MenuItem.Create`, `DailyMenu.Publish(date, …, today: date)`, `Order.Place` (each line at its dish's seed price, D66; every order paid `AtCounter`), `MarkPickedUp`, `MarkNoShow`, `Cancel` with that day's instants) and the repositories and unit of work, one save per day, so every rule (stock ≥ 0, slot capacity, one order per student and day) holds in the seeded data too. Working days only, ending the last working day before today. Demand: weekday shape (Monday high, Friday low), slow trend, noise, an exam-period dip, holidays skipped, from `Random(seed)`. Dishes are named `"<name> (SYNTHETIC)"`; each order's pickup window chosen **while planning the day**, and every window's capacity sized from the orders planned into it plus a margin, like the stock (one capacity for all windows let the lunch-peak windows overflow now and then: `PickupSlot.Full`); about 92 % picked up, 5 % no-show, 3 % cancelled, a cancel **halfway between placing and the cutoff** (a fixed delay can land after the cutoff, and R2 refuses it). A step the domain refuses is a bug in the tool: it stops with the error code, never skips. Time zone, cutoff and holidays come from the API's `appsettings.json` (`--settings`), so seeded days are the forecast's working days. **Ratings (Sprint 8, S1; R31, D65):** about 40 % of the picked-up orders get a thumbs up or down for every dish (`SeedDish.LikedShare`, different per dish), through `DishRating.Rate(order, [], ratings, todayLocal: day, nowUtc: an hour after the pickup window)` and `IDishRatingRepository.AddAsync`, saved with the day. They draw from `SyntheticRatings`, whose `Random` is `SyntheticRatings.StreamFor(seed)`, **never** the `Random` that plans the orders: any new random draw for something added after the orders goes on its own stream too, or the same seed stops giving the same orders and README §10.6's Evaluate numbers no longer match. It refuses to run when the range already has a menu (tell the user to delete `canteen.db`), and prints a summary marked SYNTHETIC (ratings and their thumbs-up share included).
17. **Evaluate:** `dotnet run --project tools/CampusCanteen.Evaluate -- --weeks 6 [--db <path>] [--settings <path>]`, read-only. It reads the series through `IDemandSeriesSource` and `ForecastPlan.Series` (D6, D38), up to yesterday, then a rolling-origin backtest (`Backtest.Run`): for each of the last `weeks` **calendar** weeks of the series, forecast that week's working days (fewer than 5 in a holiday week or the last, unfinished one) from every working day before it, with SSA and with the baseline (the same classes the API uses), rounded up and clipped at 0 as the API answers. It prints MAE by week, overall and per weekday, and the verdict, marked SYNTHETIC when a dish name says so. Its numbers go into the README §10.6 table by hand, one row per run. If SSA does not beat the baseline, `Ai:Provider` stays `Baseline` and the README says why (the brief's lesson). Run 1 (11 Nov 2026): SSA 39.5 vs baseline 17.4. Since D73 it also compares the seasonal median (`--median-weeks n,n`, 1..10, distinct, default 5), listed before the baseline; a candidate is served only if it beats the baseline over 20 weeks on both seeds (42, and 99 with `--exam-weeks 22,23`): run 3 (20 Dec 2026) kept the baseline (§10.6). Run 2 (20 Dec 2026, Sprint 9 item 3's evidence): the last 20 weeks (`--weeks 20`, the tool's most) on two 26-week seeds, the best SSA variant 36.7 vs 24.7 (seed 42) and 30.2 vs 28.2 (seed 99); the baseline still wins.

**Tests**
18. `CampusCanteen.Forecasting.Tests` (xUnit, `unit-testing` conventions): the calendar (weekends, holidays, month ends), the plan (before and after the cutoff, Friday to Monday, a holiday in between), the baseline and fake exactly, SSA on a SYNTHETIC weekly series (follows Monday high / Friday low, interval contains the point, 20 days → `NotEnoughHistory` without calling ML.NET). Handler tests use fakes for the series source, the forecaster and the log. Integration tests run the real API with `Ai:Provider` `MlNet` on seeded orders, so CI (Linux x64) proves ML.NET loads. `HostInfo`'s platform branches are the only coverage exclusion, with that reason.

## Example: the SSA forecaster's core

```csharp
public Result<StepForecast[]> Forecast(IReadOnlyList<int> history, int steps)
{
    // D35: ML.NET checks the trainSize parameter, not the rows; with too few it "trains" and forecasts zeros.
    if (history.Count <= 2 * WindowSize)
    {
        return ForecastErrors.NotEnoughHistory(history.Count, 2 * WindowSize + 1);
    }

    try
    {
        var prediction = _fit(history, steps);   // FitAndPredict below; an internal constructor swaps it in tests
        return Enumerable.Range(0, steps)
            .Select(i => new StepForecast(prediction.Portions[i], prediction.Lower[i], prediction.Upper[i]))
            .ToArray();
    }
    catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException
        or TypeInitializationException or BadImageFormatException)
    {
        // ML.NET's native MKL is x64 only (risk 12): the handler serves the baseline instead. Only native-load
        // failures: an ML.NET bug (InvalidOperationException, ArgumentException) must fail loudly, not fall back.
        return ForecastErrors.ModelUnavailable(exception.GetType().Name);
    }
}

private static SsaPrediction FitAndPredict(IReadOnlyList<int> history, int steps)
{
    var ml = new MLContext(seed: 0);   // per call: the forecaster is a singleton shared by concurrent requests
    var data = ml.Data.LoadFromEnumerable(history.Select(value => new SeriesPoint { Portions = value }));
    var model = ml.Forecasting.ForecastBySsa(nameof(SsaPrediction.Portions), nameof(SeriesPoint.Portions),
            windowSize: WindowSize, seriesLength: SeriesLength, trainSize: history.Count, horizon: steps,
            confidenceLevel: ConfidenceLevel, confidenceLowerBoundColumn: nameof(SsaPrediction.Lower),
            confidenceUpperBoundColumn: nameof(SsaPrediction.Upper))
        .Fit(data);
    using var engine = model.CreateTimeSeriesEngine<SeriesPoint, SsaPrediction>(ml);
    return engine.Predict();
}
```

## Done when

- [ ] `dotnet build` 0 warnings (complexity ≤ 10); no `DateTime.Now`/`UtcNow`/`Today` in `src/` or `tools/`.
- [ ] Forecasting, handler and integration tests pass; coverage of the domain, the handlers and `CampusCanteen.Forecasting` is 100 % (exclusions listed in README §11 with a reason).
- [ ] `GET /api/v1/menu/forecast?days=5` and `GET /api/menu/forecast?days=5` answer the same on a seeded database; with no history, `422 Forecast.NotEnoughHistory`; `days=0` or `11`, `400 Forecast.InvalidDays`; stock and menus unchanged (R10); one `ForecastLogs` row per call.
- [ ] Postman requests for the slice (`postman-newman`), Newman green twice.
- [ ] The Seed tool fills a fresh `canteen.db` reproducibly (same seed, same data) and labels it SYNTHETIC.
- [ ] README updated in the same change: §7 (routes, codes), §8.2, §10, §11, §15, §17.
- [ ] If the change made anything in *Context* untrue, *Context* is updated in the same change.
- [ ] If the run went wrong somewhere (wrong output, a missing rule), the skill is fixed too and the skill log (`docs/prompts/`, the sprint's file) says what changed and why (D26).
