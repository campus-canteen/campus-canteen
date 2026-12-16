# ADR-072: The order rush under HTTP load

- **Status:** Accepted
- **Date:** 2026-12-15 (Sprint 8, item 12)
- **README:** §15 D72 · §12 Sprint 8 (item 12) · §8.2, §9.3, §11, §13 and §17

## Context

The hard rule, that stock never goes negative (R4, §9), and its money twin, that a wallet never goes below zero (R33, D66), are proven three ways today:
- deterministic tests;
- in-process load tests (`PlaceOrderLoadTests`, `WalletLoadTests`: parallel handlers on a shared SQLite file, 5 to 10 runs);
- the live Postman demo of two students racing for the last portion (`run-hard-rule-demo.ps1`).

None of them sends a crowd through the real server: Kestrel, the cookie sign-in checked against the database on every request (D42), the sign-in limit (R30), the JSON binding and the error mapping. Nor does any of them measure how long an order takes when the whole canteen orders before the cutoff.

## Decision

- **k6** (Grafana), a script in `load/`. k6 is installed in CI with its official action at a pinned version; on a laptop, as a single binary (README §17).
- **The scenario, the morning rush:**
  - The script sets up its own data. It reads the manager's and the counter's credentials from `.dev-accounts.json` (D69). It asks the API for a day whose menu is still open, as the Postman collection does, so no cutoff is changed. It creates a dish with few portions on that day's menu, signs up about 200 students through the Development mail route (R23, R24), and funds each wallet through the counter's top-up (route 44).
  - Then all students sign in and order the last portions at the same moment, `Wallet` and `AtCounter` mixed. A second phase has students with money for one order only send two orders at once.
- **Thresholds fail the run:**
  - never more orders accepted than portions (R4), and `portionsLeft` read back as 0;
  - no wallet below zero, read back through the student's own wallet route (R33);
  - only the expected refusals (`DailyMenu.SoldOut`, `Concurrency.Conflict`, `Wallet.InsufficientFunds`) and no 5xx;
  - a 95th-percentile order latency under a limit set from the first runs.
- **Where it runs:** in the API job of CI, after Newman, against the same API and database (Newman's data does not touch the script's, whose names carry the run's id). It also runs locally against a Development API. The results go to §9 (a fourth proof) and §11.

## Consequences

- The hard rule is proven over real HTTP on every pull request, and the latency of the rush is measured, not guessed.
- CI's API job takes about a minute more.
- The numbers measure one GitHub runner or one laptop, not a production server (there is none, a hosted deployment is out). They are read as a regression signal, not as capacity.

**Rejected:**
- NBomber (C#, the team's language, but licensed for non-commercial use only: to be checked for each use);
- a load test inside `dotnet test` (it would not go through the real server and its middleware, which is the point).

## As built

- **k6 version:** `2.4.0` locally (`windows/amd64`) and pinned in `.github/workflows/ci.yml` via `grafana/setup-k6-action@v1` (`k6-version: '2.4.0'`).
- **Script:** `load/order-rush.js` (200 `@info.uaic.ro` students created per run through routes 32, 34 and 33; 120 wallets topped up via route 44):
  - **Phase 1 (`order_rush`, R4):** 160 virtual users (`Wallet` and `AtCounter` mixed) synchronised to a shared timestamp, ordering 1 portion each of a 50-portion dish on the next free working day (`day1`). `teardown()` reads back `portionsLeft == 0` as the manager.
  - **Phase 2 (`double_spend`, R33):** 40 virtual users starting at `25s`, each funded for exactly one portion, sending two `Wallet` orders at once (`http.batch`) on `day1` and `day2` (two days so R11's one-order-per-day rule does not mask the wallet race, matching `WalletLoadTests`). Students are lightly staggered (`150 ms` apart) so each student's pair of requests competes on its own `Wallet.Version` rather than starving on the shared dish row. Refusals are checked as `422 Wallet.InsufficientFunds` or `409 Concurrency.Conflict`, and `GET /api/v1/me/wallet` confirms balance `>= 0` (`0` after one accepted order).
- **Measured locally** (two consecutive runs on one Development API right after Newman × 2 on a fresh SQLite database):
  - **Run 1 (71.7 s):** Phase 1 `50 × 201`, `30 × DailyMenu.SoldOut`, `80 × Concurrency.Conflict`, `portionsLeft == 0`; Phase 2 `40 × 201`, `40 × 422 Wallet.InsufficientFunds`, `0 × Concurrency.Conflict`, `0 %` wallet violations; `place-order` latency `avg 1140.1 ms`, `med 1596.6 ms`, **`p(95) 1684.2 ms`**, `max 2594.5 ms`; `checks 100 %`, `0 × 5xx`.
  - **Run 2 (72.3 s):** Phase 1 `50 × 201`, `37 × DailyMenu.SoldOut`, `73 × Concurrency.Conflict`, `portionsLeft == 0`; Phase 2 `40 × 201`, `40 × 422 Wallet.InsufficientFunds`, `0 × Concurrency.Conflict`, `0 %` wallet violations; `place-order` latency `avg 1195.5 ms`, `med 1620.7 ms`, **`p(95) 2042.5 ms`**, `max 3511.5 ms`; `checks 100 %`, `0 × 5xx`.
- **Chosen latency limit:** `http_req_duration{name:place-order}` **`p(95) < 5000`** (5 s). SQLite serialises writes on one file (D29), so 160 simultaneous orders queue behind a single writer (`p(95)` ~1.7–2.0 s locally). A 5 s limit gives ~2.5× headroom for shared GitHub Actions runner variance while still failing on lock contention approaching SQLite's 30 s busy timeout or query regressions.
- **CI summary & job budget:** `handleSummary()` writes a Markdown table to `K6_SUMMARY_MD`, appended to `$GITHUB_STEP_SUMMARY` even if a threshold fails. At ~72 s per run, the API job stays well within its existing `timeout-minutes: 20`.
