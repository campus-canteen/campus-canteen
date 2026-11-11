# ADR-022: Cyclomatic complexity of at most 10, enforced by the build

- **Status:** Accepted
- **Date:** 2026-10-28 (Sprint 2, teacher feedback on Sprint 1)
- **README:** §15 D22 · §4 · §13

## Context

The teacher's Sprint 1 feedback: cyclomatic complexity was too high. `DailyMenu.Update` measured **18** (CA1502); `Publish`, `Order.Place` and `UpdateMenuItemEndpoint` were at 8. Nothing stopped it from growing again.

## Decision

No method may exceed a cyclomatic complexity of **10**. `CodeMetricsConfig.txt` sets `CA1502: 10`, and `.editorconfig` makes CA1502 a build error, so a method above 10 fails `dotnet build` locally and in CI.

## Consequences

- `DailyMenu.Update` was split into small steps (validate, plan entries, plan slots, apply); "create every child, stop at the first error" became one helper, `ResultList.CreateAll`; endpoints are two statements, with mapping on the request (`ToCommand()`).
- The highest method went from 18 to 7.
- A handler that grows past 10 moves a step into a private method (`cqrs` skill).
