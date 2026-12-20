# ADR-025: M1 may merge their own pull requests without an approval

- **Status:** Superseded by [D77](077-everyone-may-merge-own-prs.md) (2026-12-20): everyone may merge their own PRs
- **Date:** 2026-11-04 (Sprint 3)
- **README:** §15 D25 · §13

## Context

`main` was protected for everyone, admins included: every PR needed one approval. Teammates are often unavailable to review for hours, and the tech lead's work was blocked waiting.

## Decision

M1, the only repository admin, may merge their own PRs without an approval: `main`'s protection no longer applies to admins. Every other PR still needs one approval, and CI stays required for everyone.

## Consequences

- M1 still opens a PR with the template for every change, so the history and the checks stay the same.
- A teammate's review of M1's PRs is welcome but optional.
