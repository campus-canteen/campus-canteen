# ADR-077: Everyone may merge their own pull requests

- **Status:** Superseded by [D79](079-the-repository-in-an-organization.md) (decided 2026-12-21), once the repository is transferred to the organization; until then this decision applies
- **Date:** 2026-12-20 (Sprint 9)
- **README:** §15 D77 · §13 · §2
- **Supersedes:** [D25](025-m1-may-merge-own-prs.md)

## Context

Since D25 only M1, the repository's one admin, could merge a PR without an approval; every teammate's PR waited for one. M1 wanted M5 to merge their own PRs as well. GitHub cannot do that for one collaborator here: the repository belongs to a personal account, where every collaborator has the same access and a branch rule can name no one as an exception ("Actors may only be added to bypass lists when the repository belongs to an organization", GitHub's docs). Moving the repository to an organization would allow it, and M1 plans that move for later.

Both CI jobs were also required checks. Hosted CI cannot run until January (the free Actions minutes are used up), so no teammate's PR could pass them: only M1, as admin, could merge anything.

## Decision

Until the repository moves to an organization, `main` asks for **no approval and no passing check**: every member may merge their own PR. The rest of `main`'s rule stays: a PR is the only way in (no direct push), conversations must be resolved, history stays linear, merges are squashes, and force-pushes and deletion are refused.

The checks still matter, by agreement instead of by GitHub: **before merging, the author runs CI's steps locally** (README §13, CI pipeline: the build, code style, the clock check, the tests with the coverage gate, Newman twice; for frontend changes `npm run lint`, `npm run build`, `npm run i18n:check`, `npm test` and the end-to-end tests) and says in the PR that they passed. When hosted CI runs again, a PR is merged only once both jobs are green.

## Consequences

- A review is welcome but optional. The review ring (§2) says whom to ask when you want one.
- Nothing on GitHub stops a PR that breaks the build or the tests: the local checks and the PR's *Checks* table are what keep `main` green. A broken `main` is fixed first, by whoever merged it.
- `ci.yml` is unchanged and runs on every PR when minutes are available; only its status as a *required* check is gone.
- When the repository moves to an organization, a new decision sets the rules there: the required checks come back, and approvals may too, with named exceptions.
