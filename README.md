# CampusCanteen

> Lunch pre-orders for the campus canteen. Students pick lunch in the morning and collect it in a fixed 15-minute window; the kitchen gets a **demand forecast** (ML.NET, SSA time series) for the next working days.

![.NET 11](https://img.shields.io/badge/.NET-11-512BD4) ![EF Core + SQLite](https://img.shields.io/badge/EF%20Core-SQLite-003B57) ![ML.NET](https://img.shields.io/badge/ML.NET-TimeSeries%20(SSA)-blue) ![Team](https://img.shields.io/badge/team-5%20people-success) ![Status](https://img.shields.io/badge/status-in%20development-yellow) [![CI](https://github.com/IntCommandNew/campus-canteen/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/IntCommandNew/campus-canteen/actions/workflows/ci.yml?query=branch%3Amain)

**Stack:** .NET 11 minimal APIs · vertical slices · hand-written CQRS handlers · Repository + Unit of Work · EF Core with SQLite · `Result<T>` for expected errors · `TimeProvider` for every clock-dependent rule · xUnit + FluentAssertions 7.* with hand-written fakes · coverlet + ReportGenerator · Postman collections for API tests · ML.NET (`Microsoft.ML.TimeSeries`, `ForecastBySsa`) · code generated from our own Claude skills (`.claude/skills/`).

**Shape:** 3 aggregates · 9 business slices + 1 AI slice (from the brief) · 8 CRUD slices (from Sprint 1) · 1 hard concurrency rule.

> **Sources of truth.** Two documents are **binding** and are not ours to change: the project brief (*"5 new projects with an AI module"*, F. Olariu, Oct 2026, project 3 CampusCanteen) and the teacher's **sprint assignments for Sprints 0, 1 and 2** (summarised in [§12](docs/readme/12-sprints.md)). From Sprint 3 the team plans its own sprints. This README is our plan: it can change at any time, but it must always comply with those documents. When they disagree with this README, the README is wrong and gets fixed in the same week.

## Quick start

From the repository root, with the .NET 11 SDK and Node.js 22.22.3+ or 24.15+ (the whole guide: [§17](docs/readme/17-getting-started.md)):

```bash
dotnet run --project tools/CampusCanteen.Seed -- --dev-accounts   # once per machine: the staff accounts' credentials (D69)
dotnet run --project src/CampusCanteen.Api                         # the API on http://localhost:5080
cd frontend && npm ci && npm start                                 # the UI on http://localhost:4200
dotnet test                                                        # every backend test
```

## Is it green?

Nothing needs to be installed to see the results: CI builds and tests every pull request and every commit on `main` ([`ci.yml`](.github/workflows/ci.yml), [§13](docs/readme/13-how-we-work.md)), and the badge above is `main`'s last run.

- **Where the evidence is:** open [the CI runs on `main`](https://github.com/IntCommandNew/campus-canteen/actions/workflows/ci.yml?query=branch%3Amain), then a run. Its **summary page** shows both coverage tables, the backend's (ReportGenerator) and the frontend's (Vitest), and each step's log shows the tests and Newman. Under **Artifacts** at its foot are the full HTML reports, `coverage-report` and `frontend-coverage-report`, kept 7 days ([D34](docs/adr/034-short-ci-artifact-lifetimes.md)); the reports are never committed ([D46](docs/adr/046-coverage-report-not-committed.md)).
- **The numbers** (`main` on 15 Dec 2026, with the notifications' API and emails and the student's spending, its API and its page): **2324 backend tests** (1369 unit, 955 integration) with **100 %** of the domain's and handlers' lines (3992/3992) and branches (1321/1321), a gate CI enforces; the Postman collection, **596 requests and 1345 assertions, green twice** on one database in Newman; **1684 frontend specs**; **79 end-to-end runs** in Chromium (2 skipped by design) and the late run. [§11](docs/readme/11-testing-strategy.md) keeps them current, and each sprint's entry in [`REVIEW.md`](REVIEW.md) records them at its end.

## Team

M1 Iacob David-Gabriel (tech lead) · M2 Bîlu Melora-Cristiana · M3 Maftei Teodora · M4 Isari Andrew · M5 Georgică Dănuț-Liviu. Who owns which slice, and who reviews whom: [§2](docs/readme/02-team.md).

## Chapters

The plan is one chapter per section in [`docs/readme/`](docs/readme/), keeping its number: "README §5" anywhere in the code or the docs is [§5](docs/readme/05-business-rules.md). Each sprint's plan and record is in [`docs/sprints/`](docs/sprints/), the decisions' records in [`docs/adr/`](docs/adr/), the skill log in [`docs/prompts/`](docs/prompts/README.md) and the code reviews in [`REVIEW.md`](REVIEW.md).

| § | Chapter |
| --- | --- |
| §1 | [The problem in one paragraph](docs/readme/01-problem.md) |
| §2 | [Team and responsibilities](docs/readme/02-team.md) |
| §3 | [Scope](docs/readme/03-scope.md) |
| §4 | [Domain model](docs/readme/04-domain-model.md) |
| §5 | [Business rules catalogue](docs/readme/05-business-rules.md) |
| §6 | [Use cases](docs/readme/06-use-cases.md) |
| §7 | [API surface](docs/readme/07-api-surface.md) |
| §8 | [Architecture](docs/readme/08-architecture.md) |
| §9 | [The hard rule: stock never goes negative](docs/readme/09-the-hard-rule.md) |
| §10 | [AI module: GetDemandForecast](docs/readme/10-ai-module.md) |
| §11 | [Testing strategy](docs/readme/11-testing-strategy.md) |
| §12 | [Sprint plan](docs/readme/12-sprints.md) |
| §13 | [How we work](docs/readme/13-how-we-work.md) |
| §14 | [Risks](docs/readme/14-risks.md) |
| §15 | [Decisions](docs/readme/15-decisions.md) |
| §16 | [Verify before building](docs/readme/16-verify-before-building.md) |
| §17 | [Getting started](docs/readme/17-getting-started.md) |
| §18 | [Final deliverables checklist](docs/readme/18-final-deliverables.md) |

---

*Binding sources: project brief "5 new projects with an AI module" (F. Olariu, Oct 2026) and the teacher's assignments for Sprints 0–2 (§12). Everything else in this README is our plan, including the sprints from Sprint 3 on: rules and thresholds can be changed by the team, and every change is recorded as an ADR.*
