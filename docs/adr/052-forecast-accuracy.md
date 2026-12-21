# ADR-052: Forecast accuracy is a one-working-day-ahead backtest

- **Status:** Accepted
- **Date:** 2026-12-01 (Sprint 6, FA1)
- **README:** §6 UC-23 · §7 route 31 · §10.9 · §12 Sprint 6 · §15 D52
- **Amended by:** [D73](073-forecast-chosen-on-evidence.md) (20 Dec 2026): a second view, every candidate week by week

## Context

The manager needs to compare what the configured forecaster would have predicted with what students actually ordered. A weekly forecast from one origin does not show how the model behaves when it is asked for only the next day, and the standalone Evaluate tool had its own backtest implementation.

The comparison must use the same D6 working-day demand series and baseline as the forecast, without changing business state or writing telemetry. No-order working days inside the history remain zeroes; they must not create an undefined percentage error.

## Decision

The Manager-only `GET /api/v1/menu/forecast/accuracy?days=10` route is available only under `/api/v1`; it is not mapped to the brief's `/api` forecast alias. `days` defaults to 10 and accepts 5–20. The handler reads the latest `days` finished working days with orders using `IDemandSeriesSource` and `ForecastPlan.Series`, and scores each target independently from the series strictly before that date.

The response includes the name of the forecaster that answered, its MAE and MAPE, the seasonal-naive baseline's MAE and MAPE, and one row per scored day with its date, ordered portions, forecast portions and baseline portions. MAPE omits zero-ordered days. If there are too few scored days, the primary cannot answer and its baseline fallback cannot answer, or the baseline cannot produce its comparison, the API returns `Forecast.NotEnoughHistory` (422); values outside 5–20 return `Forecast.InvalidAccuracyDays` (400). A primary forecaster failure falls back to seasonal naive, as in `GetDemandForecast`.

The weekly Evaluate and one-day API evaluation call one shared, pure backtest implementation in `CampusCanteen.Forecasting`. Evaluate retains its weekly periods and its existing output. The accuracy query is read-only and does not add `ForecastLogs` rows.

## Consequences

- The API and Evaluate cannot drift in their backtest-origin, forecast-rounding or error-handling logic.
- The accuracy endpoint has no persistence change, migration, frontend contract or `/api` alias.
- Unit tests cover weekly compatibility, one-day origins, the zero-order MAPE rule, fallback and insufficient history; integration tests cover the HTTP contract, read-only behavior and manager-only authorization. Postman covers the data-dependent success/no-history branch and every reachable validation code.

## Amended by D73 (Sprint 9)

Route 31 is unchanged. Beside it, route 69 (`GET /api/v1/menu/forecast/backtest?weeks=6`, §10.10) shows the manager every candidate (the served forecaster, SSA, the seasonal median and the baseline) week by week, with Evaluate's weekly backtest instead of one day ahead, so the Forecast page shows why the served forecaster is served.
