# ADR-071: Mutation testing of the domain and the handlers

- **Status:** Accepted
- **Date:** 2026-12-15 (Sprint 8, item 11)
- **README:** §15 D71 · §12 Sprint 8 (item 11) · §8.2, §11, §13 and §17

## Context

The domain and the handlers are covered at 100 % of lines and branches (README §11), and CI fails below that. Coverage says a line ran; it does not say a test would fail if the line were wrong. A test that calls a method and asserts nothing, or asserts only part of the result, keeps the coverage and checks less than it seems. The teacher's review of 10 Dec rated testing 9/10 without running the tests (no .NET SDK in its sandbox), so how strong the tests are is ours to show.

Mutation testing measures that: a tool changes the code one small way at a time (a `<` into `<=`, a `true` into `false`, a removed call), runs the tests against each change (a *mutant*), and counts the mutants no test noticed (*survivors*). The score is the share killed.

## Decision

- **Stryker.NET**, as a local dotnet tool pinned in `.config/dotnet-tools.json` beside ReportGenerator, with its configuration in the repository.
- **What it mutates:** `CampusCanteen.Domain` and the handlers (`*Handler.cs` under `src/CampusCanteen.Api/Features/`), the code the 100 % gate covers. **What kills the mutants:** the unit tests, `CampusCanteen.Domain.Tests` and `CampusCanteen.Api.Tests`. The integration tests are too slow to run against every mutant.
- **Where it runs:** its own workflow, `.github/workflows/mutation.yml`, once a week and by hand (*Run workflow*), never in a pull request's CI. The HTML report is uploaded as an artifact, kept 7 days (D34), and the score is written to the run's summary page.
- **No gate at first.** The first run's survivors are read one by one. A real gap gets a test that asserts the behaviour, not one written to kill the mutant. An equivalent mutant (one that changes nothing observable) is left, and the reason recorded. The score is recorded in §11. A failing threshold (Stryker's `break`) can follow once the score is stable, as a decision of its own.

## Consequences

- The weekly run shows whether new code comes with tests that check it. A pull request's CI stays as fast as it is.
- The score and what the survivors taught go into §11, and into the `unit-testing` skill when a rule follows from them.
- One more tool to keep up to date: its version is pinned in `.config/dotnet-tools.json`, like ReportGenerator's.

**Rejected:**
- a job in every PR's CI (15 to 40 minutes on every pull request);
- local runs only (nothing would show the score over time, and the result would depend on who ran it).

## As built

- **Tool and SDK:** `dotnet-stryker` `5.2.0` pinned in `.config/dotnet-tools.json`, running on the .NET 11 SDK from `global.json`.
- **Configurations:** one `stryker-config.json` per mutated project, placed in the test project's folder so Stryker runs outside the repository root (where `CampusCanteen.slnx` triggers solution mode and rejects `--test-project`):
    - `tests/CampusCanteen.Domain.Tests/stryker-config.json`: mutates `CampusCanteen.Domain.csproj`, tested by `CampusCanteen.Domain.Tests.csproj` and `../CampusCanteen.Api.Tests/CampusCanteen.Api.Tests.csproj`.
    - `tests/CampusCanteen.Api.Tests/stryker-config.json`: mutates `CampusCanteen.Api.csproj` filtered to `**/Features/**/*Handler.cs`, tested by `CampusCanteen.Api.Tests.csproj`.
    - Both use `html`, `progress` and `markdown` reporters, and thresholds `high: 80`, `low: 60`, `break: 0` (no gate).
- **Workflow:** `.github/workflows/mutation.yml`, running on `ubuntu-latest` (`timeout-minutes: 30`) every Monday at `04:00 UTC` and on `workflow_dispatch`. It appends both Markdown reports to `$GITHUB_STEP_SUMMARY` and uploads the HTML reports as the `mutation-report` artifact (`retention-days: 7`).
- **Follow-up (16 Dec, §11):** a local run on `main` after notifications scored 82.45 % (domain) and 92.16 % (handlers); 28 unit tests closed the real gaps (84.05 % and 93.54 %), and the 216 mutants that remain (survived or uncovered) are listed in §11 with their reason (error texts, null guards, equivalent changes).
- **First CI run** ([run #49619439518](https://github.com/campus-canteen/campus-canteen/actions/runs/49619439518), total duration 10m 35s):
    - **Domain (`CampusCanteen.Domain`):** **82.51 %** (755 killed, 158 survived, 2 no coverage; 8m 6s).
    - **API handlers (`**/Features/**/*Handler.cs`):** **91.96 %** (698 killed, 61 survived; 1m 50s).
