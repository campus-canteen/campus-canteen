# ADR-026: How we use the Claude skills from Sprint 3

- **Status:** Accepted (replaces [ADR-020](020-code-after-sprint-2.md))
- **Date:** 2026-11-04 (Sprint 3)
- **README:** §15 D26 · §13

## Context

Sprint 2 required all code to come from our skills, with every run logged. From Sprint 3 that is no longer required, but the skills hold our conventions and the lessons of earlier runs, and the teacher advised giving each skill a section with its context.

## Decision

- Skills are used for the important, repeated work: slices, persistence, tests, reviews. Small or one-off tasks need no skill, and code may be edited by hand.
- When a skill gives wrong output, the skill is fixed too, and `PROMPTS.md` records what changed and why, so later runs do not repeat the mistake.
- Every skill starts with a *Context* section (paths, types, the README sections that hold the rules), kept true in the same PR as the code it describes.
- At every sprint end the `code-review` skill reviews `main` and appends that sprint's entry to `REVIEW.md`.

## Consequences

- `PROMPTS.md` is the log of skill changes and lessons, not of every run.
- A skill whose *Context* no longer matches the code is a defect, fixed in the same PR.
