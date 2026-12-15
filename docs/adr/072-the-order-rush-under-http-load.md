# ADR-072: The order rush under HTTP load

- **Status:** Accepted
- **Date:** 2026-12-15 (Sprint 8, item 12)
- **README:** §15 D72 · §12 Sprint 8 (item 12) · later §9, §11, §13 and §17 in the item's PR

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
