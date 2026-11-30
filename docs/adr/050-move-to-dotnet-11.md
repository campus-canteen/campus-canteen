# ADR-050: The move to .NET 11 and ML.NET 6

- **Status:** Accepted
- **Date:** 2026-11-30 (Sprint 6, item 8)
- **README:** §15 D50 · §12 Sprint 6 (item 8) · §8.2 · §11 · §14 (risks 1 and 12) · §16 · §17

## Context

On 30 Nov 2026 the teacher added a task to Sprint 6: move the application to the new .NET version, and report at the sprint's presentation what had to change because of it. Until then the application ran on .NET 10 (SDK 10.0.401, runtime 10.0.12), EF Core and ASP.NET Core 10.0.12, and ML.NET 5.0.1.

- **.NET 11** reached general availability on 10 Nov 2026 (runtime 11.0.0, SDK 11.0.100, C# 15). It is a standard-term release, supported until 14 Nov 2028, the same day as .NET 10, which is a long-term release. The move costs no support time.
- **EF Core 11** targets `net11.0` only, so EF Core and the target framework must move together.
- **ML.NET 6.0.0** was released on 11 Nov 2026. Like 5.0.1 it targets .NET Standard 2.0, and its release notes list no change to the time series (`ForecastBySsa`). M1 chose to move to it in the same change.

## Decision

The application, its tools and its tests run on **.NET 11**: SDK 11.0.100 (`global.json`, newest 11.0 feature band), `net11.0` for every project, every `Microsoft.*` package at **11.0.0**, and **ML.NET 6.0.0**. Nothing else is upgraded (xUnit, the test SDK, coverlet and FluentAssertions 7.* already run on .NET 11; FluentAssertions stays on 7.* as Sprint 2 requires).

## What had to change, and why

| # | File | Change | Why |
| --- | --- | --- | --- |
| 1 | `global.json` | SDK `10.0.100` → `11.0.100` (`rollForward: latestFeature` kept) | Every laptop and CI pick the .NET 11 SDK; `actions/setup-dotnet` reads this file, so CI needed no change |
| 2 | `Directory.Build.props` | `net10.0` → `net11.0` | One line moves all 11 projects |
| 3 | `Directory.Packages.props` | `Microsoft.EntityFrameworkCore.Sqlite` and `.Design`, `Microsoft.Extensions.Configuration.Json`, `Microsoft.Extensions.DependencyInjection`, `Microsoft.AspNetCore.Mvc.Testing`: 10.0.12 → 11.0.0 | EF Core 11 runs only on .NET 11; the `Microsoft.*` packages stay on one patch, as before |
| 4 | `Directory.Packages.props` | `Microsoft.ML`, `Microsoft.ML.TimeSeries`: 5.0.1 → 6.0.0 | M1's choice, made with the move |
| 5 | `CampusCanteen.Infrastructure.csproj`, `Directory.Packages.props` | `Microsoft.Extensions.Configuration.Abstractions` and `Microsoft.Extensions.DependencyInjection.Abstractions` references removed | .NET 11 includes these libraries in the shared framework (*Some Microsoft.Extensions packages included in shared framework*). Restore warns NU1510 for a reference that is no longer needed, and `TreatWarningsAsErrors` makes that an error. The code uses the same types, now from .NET itself |
| 6 | `.config/dotnet-tools.json` | ReportGenerator 5.5.12 → 5.6.1, `dotnet-ef` 10.0.12 → 11.0.0 | Both tools are pinned with `rollForward: false` and ship only for the .NET versions they name. 5.5.12 has no `net11.0` build, so on a machine or CI runner with only .NET 11 neither tool would start (the coverage report in CI, and M1's migrations) |
| 7 | `Directory.Packages.props` | `CentralPackageTransitivePinningEnabled`; `System.Numerics.Tensors`, `System.CodeDom`, `Microsoft.Bcl.AsyncInterfaces` 9.0.4 → 11.0.0 and `System.Composition` (and its five parts) 10.0.1 → 11.0.0 | ML.NET 6.0.0 still asks for the first three at 9.0.4, the .NET 9 line, which lost support on 10 Nov 2026, and EF Core Design's Roslyn for `System.Composition` 10.0.1. Pinned to the .NET 11 line so that no package comes from an older .NET; never referenced directly |
| 8 | `GetDemandForecastHandlerTests.cs` | The fake host's runtime label `.NET 10` → `.NET 11` | A test value that describes the machine; it changes no behaviour |

No production code changed. Every app, tool and test asks for the .NET 11.0.0 runtime only (their `runtimeconfig.json`), and after change 7 no package in the restore comes from the .NET 9 or 10 line. Some packages still contain a build compiled for an older target (for example Microsoft's own `Microsoft.Data.Sqlite.Core` 11.0.0 ships `net10.0` only, ML.NET .NET Standard 2.0): that is how NuGet works, and .NET 11 runs them. The build has 0 warnings and `dotnet format --verify-no-changes` is clean: no new analyzer, obsoletion or code-style rule fired.

## Checked, same as on .NET 10

Measured on 30 Nov 2026 on the same Windows x64 laptop, first on `main` with .NET 10 and ML.NET 5.0.1, then on this change.

| Check | .NET 10, ML.NET 5.0.1 | .NET 11, ML.NET 6.0.0 |
| --- | --- | --- |
| Build | 0 warnings, 0 errors | 0 warnings, 0 errors |
| Tests | 776 passed (198 domain, 50 forecasting, 20 tools, 217 handler, 291 integration) | 776 passed, the same per project |
| Coverage (domain and handlers) | 100 %: 1466/1466 lines, 510/510 branches, 275/275 methods | 100 %: 1466/1466 lines, **506/506** branches, 275/275 methods |
| Evaluate sweep (§10.6, 40 SSA variants and the baseline, seeds 42 and 99) | — | **Identical output**, every MAE to the decimal |
| Seed, seeds 42 and 99 (26 weeks, about 96,000 rows each) | — | **Identical data** in every table (ids, tokens and password hashes are random by design and not compared); only `__EFMigrationsHistory.ProductVersion` says 11.0.0 |
| Newman, twice on one database | 222 requests, 560 assertions (Sprint 5) | 222 requests, 560 assertions, 0 failures, twice |
| End to end (Playwright, Edge), twice on one database | 29/29 (Sprint 5) | 29/29, twice |
| The forecast log's `Runtime` | `.NET 10.0.12` | `.NET 11.0.0`, on every row |

**The branch count.** Coverage counts 4 fewer branches because C# 15 compiles two `or` patterns into a single range check each: `date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)` in `WorkingDayCalendar.IsWorkingDay`, and `query.Days is < 1 or > ForecastErrors.MaxDays` in `GetDemandForecastHandler`. Each went from 6 branch outcomes to 4. The source and its behaviour are the same, and every branch is still covered.

## Breaking changes checked against our code

From Microsoft's lists for .NET 11, ASP.NET Core 11 and EF Core 11, the ones that could touch this application:

| Breaking change | Result |
| --- | --- |
| *Some Microsoft.Extensions packages included in shared framework* | **Hit us:** change 5 |
| New analyzer rules and *API obsoletions with non-default diagnostic IDs* (errors for us, with `TreatWarningsAsErrors`) | None fired |
| *Math.Round and MathF.Round return correctly rounded results* | No difference: the per-dish weights (`ForecastDishes`) and the Seed tool's numbers are identical |
| *DateOnly and TimeOnly TryParse methods throw for invalid input* (minimal APIs parse `?date=`, `?from=`) | No difference: the integration tests and Newman's invalid-date requests still answer 400 with our error codes |
| *Floating-point conversions to small integral types are saturating* | Not used: our one `(byte)` cast is from an `int` |
| *Kestrel tightens HTTP protocol compliance* | No difference for our clients (Newman, the Angular app) |
| Minimal API filters run when binding fails; antiforgery and CSRF changes | Not used: we have no endpoint filters and no server-rendered forms |
| OpenAPI 3.2 by default, `Microsoft.OpenApi` 3.x | Not used |
| EF Core 11: `Migrate()` throws when there are no migrations | We have four |
| EF Core 11: a new migration's class name includes its id and timestamp | Applies from the next migration (item 5, M1). `Migrations/*.cs` is generated code in `.editorconfig`, so the underscore rule (CA1707) does not fire |
| EF Core 11: Microsoft.Data.Sqlite and SQLitePCLRaw bundle changes | Not affected: we use the provider's default `bundle_e_sqlite3` |
| *dotnet test needs a writable VSTest artifacts base directory in containers* | CI runs `dotnet test` on the runner, not in a container; checked on the first CI run that the coverage report has every project |
| *Restore doesn't search the global packages folder for a higher package version* | Every pinned version exists on nuget.org |

ML.NET 6.0.0 ships the same Intel MKL native files as 5.0.1 (same sizes), and still no `libiomp5.so` for Linux, so Intel's OpenMP package (D40) stays.

## Consequences

- Every member installs the .NET 11 SDK (README §17). The .NET 10 SDK can stay installed; this repository no longer uses it.
- The model snapshot still says `ProductVersion` 10.0.12 until the next migration rewrites it. It is not a model change: M1 ran `dotnet ef migrations has-pending-model-changes` with `dotnet-ef` 11.0.0 on 30 Nov 2026, and it reported "No changes have been made to the model since the last migration."
- The next migration (Sprint 6, item 5) is the first one created by EF Core 11, with its new class name.
- .NET 11's first patch (11.0.1) is expected on 8 Dec 2026. It is a version bump in `Directory.Packages.props`, with every `Microsoft.*` package together.
- ADR 035 and ADR 040, Spike A in README §16 and PROMPTS.md entry 1 stay as written: they record what was true on .NET 10.
