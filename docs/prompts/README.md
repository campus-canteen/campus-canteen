# The skill log (PROMPTS)

The memory of our skills in `.claude/skills/`: every change to a `SKILL.md`, and every run that taught us something (wrong output, a missing rule, a better way to ask), so later runs do not repeat earlier mistakes (README D26). A run that went as expected needs no entry. In Sprint 2 the assignment required an entry for every run (entries 1–7).

Each entry says what we asked, which skill ran, what it produced, and what we changed in the skill and why. The [before/after section](skill-improvements.md) keeps the evidence of skills improved after bad output: the rule before, what it produced, the rule after and the re-run. Read the entries of a skill before a large run with it.

| Skill | Use it for |
| --- | --- |
| [`cqrs`](../../.claude/skills/cqrs/SKILL.md) | A slice: command or query, hand-written handler, thin endpoint, DI; the domain changes it needs |
| [`efcore-sqlite-repositories`](../../.claude/skills/efcore-sqlite-repositories/SKILL.md) | Persistence: mappings, repositories, read interfaces, the unit of work |
| [`unit-testing`](../../.claude/skills/unit-testing/SKILL.md) | Domain and handler tests, 100% coverage, the coverage report |
| [`integration-testing`](../../.claude/skills/integration-testing/SKILL.md) | Real HTTP on in-memory SQLite, status, body and database state |
| [`postman-newman`](../../.claude/skills/postman-newman/SKILL.md) | The Postman collection: layout, checks on every request, every error code, re-runnable in Newman |
| [`angular-frontend`](../../.claude/skills/angular-frontend/SKILL.md) | The desktop UI in `frontend/`: pages, components, typed services, models, the API's clock (D31) |
| [`frontend-testing`](../../.claude/skills/frontend-testing/SKILL.md) | Frontend specs (Vitest on jsdom) and end-to-end flows (Playwright), re-runnable on one database |
| [`ml-forecasting`](../../.claude/skills/ml-forecasting/SKILL.md) | The AI module: SSA fitted per request, the baseline and fallback, the series and calendar, the forecast log, the Seed and Evaluate tools |
| [`code-review`](../../.claude/skills/code-review/SKILL.md) | A read-only findings table for the repository, a branch or a teammate's PR |

**How to log:** one entry per skill change or lesson, numbered on from the last one (numbers never change), newest last, in the current sprint's file (`sprint-NN.md`; a sprint's first entry starts its file and adds it to the list below), in the template below. When a skill produced wrong output, add a before/after section too, in [skill-improvements.md](skill-improvements.md).

## Log

Entries 1–7 are Sprint 2 (all five skills, run in the assignment's order); entries from 8 on are Sprint 3 onward.

The log is kept one file per sprint, entries numbered on across them, newest last; the evidence of skills improved after bad output is [its own file](skill-improvements.md).

- [Sprint 2](sprint-02.md): entries 1 to 7
- [Sprint 3](sprint-03.md): entries 8 to 12
- [Sprint 4](sprint-04.md): entries 13 to 35
- [Sprint 5](sprint-05.md): entries 36 to 61
- [Sprint 6](sprint-06.md): entries 62 to 87
- [Sprint 7](sprint-07.md): entries 88 to 105
- [Sprint 8](sprint-08.md): entries 106 to 126
- [Sprint 9](sprint-09.md): entries from 127

<!--
Template for the next entries:

## N · YYYY-MM-DD · <short title>

- **Asked:** "<the request, as typed>"
- **Skill:** `<name>`
- **Result:** <what was generated; build/test/Newman outcome>
- **Skill change:** <none | what changed in SKILL.md and why> (before/after below when the output was wrong)
-->
