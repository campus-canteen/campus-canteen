# ADR-040: Intel's OpenMP runtime from NuGet, so SSA runs on Linux

- **Status:** Accepted
- **Date:** 2026-11-11 (Sprint 4)
- **README:** §15 D40 · §16 · risk 12 · `THIRD-PARTY-NOTICES.md`

## Context

`SsaDemandForecaster` runs ML.NET's `ForecastBySsa`, whose math comes from Intel MKL (`Microsoft.ML.Mkl.Redist`). Spike A saw it run on Windows x64 and assumed Linux x64 alike, since the package ships `libMklImports.so`. The first CI run with real ML.NET tests (#62) proved otherwise: on the Ubuntu runner the forecaster returned `Forecast.ModelUnavailable` (the API correctly served the baseline), and four tests failed.

The cause, read from the library's ELF header: `libMklImports.so` needs **`libiomp5.so`**, Intel's OpenMP runtime. ML.NET ships it for Windows (`libiomp5md.dll`) but not for Linux, and the runner does not have it. The same header says `RPATH = $ORIGIN`: the library looks for its dependencies in its own folder first.

Options weighed:
- install an OpenMP runtime with apt in the CI job: brings back the dependency on Ubuntu's mirrors that had just broken the frontend job ([ADR-039](039-frontend-ci-job-in-the-playwright-image.md));
- run the job in a container that already has it: no public image holds the .NET 10 SDK and `libiomp5.so`, so it would need apt again or an image of our own to build and publish;
- accept "Linux serves the baseline" and skip the ML.NET tests there: CI would never run SSA;
- take the file from NuGet.

## Decision

Intel publishes the runtime on NuGet: `intelopenmp.devel.linux` (2026.2.0.863, Intel Simplified Software License, which allows redistribution with its notice). `CampusCanteen.Forecasting` references it for its files only (`ExcludeAssets`/`PrivateAssets` all) and copies `build/native/linux-x64/libiomp5.so`, with its licence as `libiomp5.LICENSE.txt`, into `runtimes/linux-x64/native/` of every build and publish output that holds the project, right next to `libMklImports.so`. The licence is reproduced in `THIRD-PARTY-NOTICES.md`.

## Consequences

- SSA runs on Linux x64 in CI, in the test projects, the tools and any Linux build or publish, with nothing installed on the machine: the file arrives with `dotnet restore`, like every other dependency.
- About 2.8 MB more in each output; the package version is pinned in `Directory.Packages.props` and moves only with a reason.
- ARM64 is still unsupported by MKL: there the forecaster returns `Forecast.ModelUnavailable` and the baseline answers (risk 12).
- A future ML.NET version that ships the runtime itself makes this unnecessary: remove the reference and the copy then.
