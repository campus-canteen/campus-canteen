# ADR-016: Separate projects for the API, the domain and the infrastructure

- **Status:** Accepted
- **Date:** 2026-10-20 (Sprint 1)
- **README:** §15 D16 · §8.2 · §8.4

## Context

Sprint 1 requires that the domain does not depend on ASP.NET. With folders in one web project, that holds only as long as everyone remembers it.

## Decision

Separate projects: `CampusCanteen.Api` (host, slices), `CampusCanteen.Domain` (one folder per aggregate, no ASP.NET, no EF Core), `CampusCanteen.Infrastructure` (EF Core + SQLite). Sprint 4 added `CampusCanteen.Forecasting`, which depends only on the domain.

## Consequences

- The compiler enforces the dependency rule: the domain cannot reference ASP.NET or EF Core.
- The API and the tools (Seed, and Evaluate in Sprint 5) share the domain, the persistence and the forecasters, so the backtest measures exactly what the API serves.
