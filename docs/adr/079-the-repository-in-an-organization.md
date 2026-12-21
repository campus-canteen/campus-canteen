# ADR-079: The repository moves to an organization

- **Status:** Accepted, in force since 2026-12-21 (the repository transferred and public; the ruleset `main (D79)` active)
- **Date:** 2026-12-21 (Sprint 9, item 8)
- **README:** §15 D79 · §13 · §2 · §12 Sprint 9 item 8
- **Supersedes:** [D77](077-everyone-may-merge-own-prs.md), once the transfer is done

## Context

The repository is `IntCommandNew/campus-canteen`, private, under M1's personal account. Two limits follow from that, and D77 was written around both:

- On a personal account every collaborator has the same access, and a branch rule cannot name anyone as an exception ("Actors may only be added to bypass lists when the repository belongs to an organization", GitHub's docs). So `main` could either ask everyone for an approval or ask no one; D77 chose no one.
- Hosted CI stopped because the free Actions minutes of a private repository ran out. With no CI that can pass, no check could be required, so D77 dropped the required checks too and left them to each author's local run.

D77 was written as a stopgap "until the repository moves to an organization". Since D77 nothing on GitHub has checked a PR before its merge: M5's fifteen PRs (#212 to #226) were checked by M1 only after they were merged (§12, Sprint 9).

The teacher does not set any rule on where or how the repository is kept, so the move is M1's decision as tech lead; the team has no objection.

## Decision

1. **The organization** is `campus-canteen`, on GitHub's Free plan, **owned by M1 and M5** (two owners, so the team cannot be locked out). M2, M3 and M4 are members with **Write** on the repository.
2. **The repository is public** once a read-only check of its full history finds no secret and no real email address in a tracked file. It is not made public before.
3. **The rule on `main`** (a ruleset) replaces D77:
   - a PR is the only way in; squash is the only merge method; history stays linear; conversations must be resolved; no force-push and no deletion (as before);
   - **both CI jobs are required** (`Build, test, Newman` and `Frontend build, specs, end to end`, §13);
   - **one approval is required**, from the review ring (§2), and a new commit dismisses it;
   - **M1 and M5 may bypass** the rule (the ruleset's bypass list), for the cases a review cannot wait for.
4. The commit history is **not rewritten**. Commits whose author email is a personal address stay as they are.

## Consequences

- D77's local-run agreement ends at the transfer: CI on GitHub is again what lets a PR merge. Until the transfer D77 still applies.
- A review is required again for M2, M3 and M4. The ring (§2) says who reviews whom. M1 and M5 can still merge without one through the bypass, and are expected to use it rarely.
- Dependabot's PRs need an approval too (or M1's or M5's bypass).
- Standard GitHub-hosted runners are free for public repositories. The plan relies on that. GitHub's current terms are checked before the ruleset requires the checks; if they changed, this decision is amended first.
- Being public, everything in the repository is readable by anyone: the team's names (§2), the README, the history, the issues. The team does not object.
- The project board is a user project of M1's account and stays there. It still shows the repository's issues and PRs.
- After the transfer GitHub redirects the old URLs, but the links in the README, the clone instructions (§17) and each clone's `origin` are updated to `campus-canteen/campus-canteen`.
- Rejected: staying on the personal account (no bypass list, so either no approvals at all or approvals for M1 too); a private organization repository (hosted CI would need paid minutes); rewriting history to remove the personal author emails (every SHA and clone would change, for addresses the authors already use in public).
