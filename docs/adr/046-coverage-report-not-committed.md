# ADR-046: The coverage report is built, not committed

- **Status:** Accepted
- **Date:** 2026-11-24 (Sprint 5)
- **README:** §15 D46 · §8.2 · §11 · §13 · §17 · amends D34's use of `coverage-report`

## Context

Since Sprint 2 the ReportGenerator HTML report has been committed in `coverage/report/` (about 100 files), because the teacher's Sprint 2 assignment asked for the coverage report as a deliverable (README §12 Sprint 2, binding). Every test or code change rewrites dozens of its files, which makes noisy diffs and merge conflicts between branches: M5's `feat/ssa-tuning` rewrote 71 of them, all of which conflicted with #84's report. M5 suggested keeping the report local.

What still asks for a report:

- The Sprint 2 deliverable was handed in at the end of Sprint 2; that sprint's commits keep the report in the history.
- The final checklist (§18) asks for 100 % coverage of domain and handlers **in CI**, not for a committed report.
- CI already builds the report on every run, fails below 100 % of lines and branches, and uploads it as the `coverage-report` artifact (D34).

Options:

1. **Keep committing it:** every branch keeps conflicting on generated files.
2. **Stop committing it:** CI's artifact and a local build (README §17, five steps) give the same report on demand.

## Decision

Option 2.

- `coverage/report/` is removed from the repository and gitignored, like `coverage/raw/` and `coverage/ci/`; the whole `coverage/` folder is local output.
- Anyone who needs the report builds it locally (README §17) or downloads `coverage-report` from a CI run (kept 7 days, D34). The numbers that matter are in README §11 and gated by CI.
- For a presentation or a hand-in, the report is built from that commit and attached, not committed.

## Consequences

- No more conflicts on generated files; a PR's diff shows only what a person wrote.
- The report at a given commit is no longer in the repository: build it from that commit, or take the CI artifact while it is kept.
- The `unit-testing` skill builds the report to check the numbers, and no longer regenerates it for a commit.
