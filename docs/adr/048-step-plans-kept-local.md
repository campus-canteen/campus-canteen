# ADR-048: Step plans stay local

- **Status:** Accepted
- **Date:** 2026-11-25 (Sprint 5)
- **README:** §15 D48 · §8.2 · §12 Sprint 5

## Context

Since Sprint 5 (#70), work larger than one PR has been split into a step plan in `docs/plans/` (one step = one PR = ideally one Claude Code session). The UI overhaul and accounts plan was committed. Each step's PR ticked its row and added an *As built* note, so every PR also changed the plan. M1 writes and reads these plans while working with Claude between sessions; the team follows the work through the README's sprint section, the PRs and the milestones. One plan, M5's parallel work, was already kept local on purpose.

## Decision

`docs/plans/` is gitignored, chosen by M1 on 25 Nov 2026. The plans stay on M1's machine as working notes between sessions; the committed plan (`sprint-5-ui-overhaul-and-accounts.md`) is removed from the repository but kept in that sprint's history.

- What the team needs stays in the repository: each sprint's scope, deliverables and who did what in README §12, decisions in §15 and `docs/adr/`, what each PR did in `PROMPTS.md` and the PRs.
- A committed document mentions a plan by name only, never as a link.

## Consequences

- PRs no longer carry plan edits, and a teammate never sees a plan that is out of date.
- A step's design notes (its *Decided defaults*) are not in the repository: what a step decides that others must know goes into the README or an ADR in that step's PR, as before.
- If M1's machine is lost, the plans are lost; the README and the PRs still record what was done.
