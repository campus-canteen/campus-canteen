*[CampusCanteen](../../README.md) · README §14 · [all chapters](../../README.md#chapters)*

# 14. Risks

| # | Risk | Likelihood | Impact | Mitigation | Owner |
| --- | --- | --- | --- | --- | --- |
| 1 | ML.NET packages do not work as expected on the .NET version we target | Low | High | Spike A (§16) on .NET 10; on .NET 11, ML.NET 6.0.0 checked against the .NET 10 sweep (D50); pin a working version; worst case the API ships with the baseline forecaster | M5 |
| 2 | SSA does not beat the baseline | Medium | Low | That is an accepted outcome: document it, serve the baseline, explain why | M5 |
| 3 | Concurrency tests are flaky on SQLite (in-memory shared cache under parallel load) | Medium | High | Deterministic two-context test as the main proof; Spike B; temp-file + WAL fallback for the load test; run load test 20× | M3 |
| 4 | Time-zone / DST bugs around the 10:00 cutoff | Medium | Medium | `TestClock` with a configurable zone; tests on both sides of each DST switch; UTC storage | M2, M3 |
| 5 | Migration merge conflicts | High | Medium | Single migrations owner (M1); model changes requested through issues | M1 |
| 6 | A member is unavailable (exams, illness) | Medium | High | Reviewer is the backup owner; small PRs; nothing lives only on a laptop | All |
| 7 | Scope creep (payments, notifications, more than one canteen); since Sprint 5, accounts (D42) and the redesign (D43) make that sprint the largest | Medium | High | §3 "Out of scope" holds unless a decision changes it (payments came in with D66 in Sprint 8, a sprint with no other large item but the profile); new ideas go to a `later` label; each sprint item ships as its own PR, so what is unfinished at a sprint's end moves to the next sprint whole | M1 |
| 8 | EF Core SQLite limitations (e.g. `DateTimeOffset` or `decimal` comparisons and aggregates in queries) | Medium | Medium | Store UTC `DateTime`; report on integer portions; check the EF Core SQLite limitations page in Spike B | M1, M4 |
| 9 | End-of-semester crunch before the February presentation | High | High | Every weekly sprint ends shippable; the brief backlog (§12) is pulled into sprints as early as they allow; the winter break is buffer, not plan | All |
| 10 | Skills generate wrong or inconsistent code, and we may not hand-fix it | High | High | Specific rules and a small output example in every `SKILL.md`; start each skill early in the sprint; iterate and log in `PROMPTS.md` | Skill owners |
| 11 | From Sprint 3 nobody sets our sprints, so the brief backlog slips toward February | Medium | High | Plan each sprint at its start from the backlog (§12) with owners and a milestone; check the remaining backlog against the weeks left at every sprint start | M1 |
| 12 | ML.NET's time series needs Intel MKL, which ships for x64 only: SSA may not load on an ARM64 laptop (Apple Silicon, Windows on ARM). On Linux x64, MKL also needs Intel's OpenMP runtime (`libiomp5.so`), which ML.NET does not ship (found on CI, 11 Nov 2026; still true of ML.NET 6.0.0, D50) | Low | Low | Our laptops and CI are x64 (Spike A); `libiomp5.so` comes from Intel's NuGet package, copied next to MKL (D40); on ARM64, or if MKL still cannot load, the forecaster returns `Forecast.ModelUnavailable` and the API serves the baseline (§8.3), which still answers the brief's question | M5 |
