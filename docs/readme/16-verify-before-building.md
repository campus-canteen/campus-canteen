*[CampusCanteen](../../README.md) · README §16 · [all chapters](../../README.md#chapters)*

# 16. Verify before building

The project brief says plainly that nothing was compiled or checked. Status of each item:

| Item | Status |
| --- | --- |
| ML.NET packages on the target .NET | **Re-checked on .NET 11 (D50, 30 Nov 2026):** `Microsoft.ML` and `Microsoft.ML.TimeSeries` **6.0.0** (11 Nov 2026, .NET Standard 2.0) on .NET 11.0.0, Windows x64 (CI runs the same tests on Linux): the Evaluate sweep (§10.6, 40 variants on two seeds) gives the same MAE to the decimal as 5.0.1 on .NET 10. **Confirmed (Spike A, 10 Nov 2026):** `Microsoft.ML` and `Microsoft.ML.TimeSeries` **5.0.1** (15 Oct 2026; a patch of 5.0.0, .NET Standard 2.0) restore and run on .NET 10.0.12, Windows x64: train, forecast with a 95 % interval, save the model to a `.zip`, load it and forecast again. On 130 SYNTHETIC days with a window of 10: training about 1 ms, load and forecast about 2 ms, the model file about 1 KB. (The spike tried saving a model; the API never does: it fits SSA on fresh data in every request, D36.) `Microsoft.ML.TimeSeries` depends on `Microsoft.ML.Mkl.Redist` (Intel MKL), which ships **x64 only** (win-x64, linux-x64, osx-x64); on an ARM64 machine SSA may not load, and the forecast falls back to the baseline (§8.3, risk 12). **Linux x64 needs one more file (found on CI, 11 Nov 2026):** `libMklImports.so` depends on Intel's OpenMP runtime, `libiomp5.so`, which the package ships for Windows only and the CI runner does not have, so SSA could not load there. It now comes from Intel's NuGet package `intelopenmp.devel.linux`, copied next to MKL (`RPATH $ORIGIN`), D40. |
| `ForecastBySsa` parameters | **Confirmed (Spike A):** `trainSize` must be greater than 2 × `windowSize` (11 days for 5, 21 for 10), `seriesLength` greater than `windowSize`; ML.NET checks the parameter, not the data, so too short a real series silently forecasts zeros. A window of 5 forecast flat; 10 follows the weekly pattern. Values in §10.4. |
| SQLite optimistic concurrency | **Confirmed (Sprint 2):** the SQLite provider does not support database-generated concurrency tokens, so the token is app-managed and set automatically in `SaveChangesAsync` (D14). Proven by committed tests (§9.3, step 1): with two `DbContext`s, the second save of the same dish entry or slot returns `Concurrency.Conflict`. |
| SQLite under parallel requests | **Decided (Spike B, D29):** stable on a file in the default journal mode and on shared-cache in-memory SQLite, once connection pooling is off; with pooling, 3 of 13 full test runs had a 500. WAL failed even on its own (1 run in 20) and is not used. |
| `Europe/Bucharest` time-zone id on Windows, Linux and the CI runner | **Confirmed (Sprint 3):** resolves on Windows (every local run) and on the CI runner (`ubuntu-latest`, Ubuntu 26.04): the app validates it at startup, and every cutoff test passes there. |
| EF Core SQLite query limitations | Check the provider limitations page (Spike B). |
| FluentAssertions licence | 7.x is Apache 2.0; later majors are not. Pin `7.*` (Sprint 2 requirement). |
| Thresholds (10:00, 15 min, N = 20) | Proposals; live in configuration. |
| Training data | None exists yet: everything starts **synthetic** and is labelled so. |

**Spikes** (small throw-away experiments, results written back into this table):

| Spike | Question | Owner |
| --- | --- | --- |
| **A** | Do `Microsoft.ML` + `Microsoft.ML.TimeSeries` restore and run on net10.0, and what is the minimum `trainSize` for `windowSize` 5 and 10? **Done:** yes (5.0.1); more than 2 × `windowSize` (11 and 21 days); use a window of 10, and check the real series length (§10.4) | M5 |
| **B** | Does the `Guid` shadow-property token give a 409 on SQLite with two `DbContext`s (**yes**); does the parallel load test stay stable (**yes, without connection pooling**, D29); does `Europe/Bucharest` resolve on Windows, Linux and CI (**yes**, all three, first CI run of #43)? **Done.** | M3 (with M1) |
