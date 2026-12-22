# CampusCanteen: instructions for Claude

University team project (5 people, .NET 11). The plan is the README's chapters: `README.md` is the front page, and each section §1–§18 is its own file in `docs/readme/` (`NN-<name>.md`, keeping its number), each sprint in `docs/sprints/`. Read the chapter you need instead of guessing.

## Sources of truth

1. **Binding, never change them, always comply:** the project brief (*"5 new projects with an AI module"*, project 3 CampusCanteen) and the teacher's assignments for Sprints 0–2, summarised in README §12 (`docs/readme/12-sprints.md` and `docs/sprints/sprint-00.md` to `sprint-02.md`). From Sprint 3 the team plans its own sprints; those plans live in README §12 and `docs/sprints/` and can change.
2. **Our plan, can change:** the README (`README.md` and its chapters in `docs/readme/` and `docs/sprints/`). If it disagrees with a binding source, the README is wrong: say so and propose the README fix.
3. If a request conflicts with the brief or the current sprint, stop and point out the conflict before doing anything.

## Keep the docs in sync

Any change to behaviour, a rule, a route, an error code, the layout or a decision must update the docs in the **same change**: rules in §5 (`docs/readme/05-business-rules.md`), routes and error mapping in §7 (`07-api-surface.md`), layout in §8.2 (`08-architecture.md`), tests in §11 (`11-testing-strategy.md`), decisions in §15 (`15-decisions.md`) together with their ADR in `docs/adr/` (`NNN-title.md`, `NNN` = the D number; mark a replaced one **Superseded**). Rule IDs (`R1`…) and decision IDs (`D1`…) are stable: add new ones, never renumber. "README §N" keeps meaning chapter N, wherever it is written.

When a new sprint starts (Sprint 3 on, planned by the team): add it to the §12 table (`docs/readme/12-sprints.md`, with its link under *Each sprint*) and give it its own file, `docs/sprints/sprint-NN.md` (goal → scope taken from the brief backlog → who does what → deliverables), remove its items from the backlog, then list the other README sections it affects. During the sprint, tick a deliverable in its sprint's file as soon as its PR is merged on `main`, with the PR number and the date (README §12), not all at the wrap-up.

## Code generation

**Sprint 2 (required by the teacher):**

- All production and test code is generated from the team's skills in `.claude/skills/`. Use the skill that covers the task; if none does, say so instead of improvising.
- **Never hand-edit generated code.** If the output is wrong, fix the `SKILL.md` and generate again.
- Every run that matters gets an entry in the skill log (`PROMPTS.md`, kept in `docs/prompts/`, one file per sprint): what was asked, which skill ran, what changed in the skill and why.

**From Sprint 3 (our choice, README D26):** use a skill for the important, repeated work (slices, persistence, tests, reviews); small or one-off tasks are done directly, and code may be edited by hand. When a skill gives wrong output, fix the skill too and log what changed and why in the skill log (`docs/prompts/`), so later runs learn from it. Each skill's *Context* section says what exists; read it instead of exploring, and update it in the same change when the code makes it untrue.

**At every sprint end:** run the `code-review` skill on `main`; it appends the sprint's entry to `REVIEW.md`.

## Hard project rules

- No `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now` or `DateTimeOffset.UtcNow` under `src/`: use `TimeProvider`. A hook enforces this.
- Only M1 creates EF Core migrations, and runs that command personally (the shared settings deny it to Claude). For a model change, describe it for an issue.
- Expected failures are `Result` errors, never exceptions.
- Synthetic data is always labelled **SYNTHETIC**.

## Team

M1 Iacob David-Gabriel (tech lead) · M2 Bîlu Melora-Cristiana · M3 Maftei Teodora · M4 Isari Andrew · M5 Georgică Dănuț-Liviu. Slice ownership and the review ring are in README §2. Address people by name or M-number; assume pronouns.

## Workflow

Branch from `main` (`feat/<slice>`, `fix/<issue>`, `test/<topic>`, `skill/<name>`, `docs/<topic>`), Conventional Commits, PR with the template, both CI jobs green and one approval from the review ring, squash merge (README §13, D79); only M1 and M5, the organization's owners, may bypass. Don't commit or push unless asked.

## Commands

- Development credentials, once per machine (D69): `dotnet run --project tools/CampusCanteen.Seed -- --dev-accounts` writes `.dev-accounts.json` and `.dev-accounts.postman_globals.json` (gitignored; the API in Development, the e2e tests and Newman's `-g` read them); never print their values
- Shared secrets (real email, Stripe's test mode; D76): `tools/with-secrets.sh dotnet run --project src/CampusCanteen.Api --launch-profile http-live-mail` (or `http-stripe`); never decrypt `secrets/dev.enc.env` to the screen or print a value
- Build: `dotnet build`
- Test: `dotnet test`
- Run API: `dotnet run --project src/CampusCanteen.Api`
- Frontend (Angular, `frontend/`, D30): `npm ci`, then `npm start` (needs the API on `http://localhost:5080`) or `npm run build`; lint `npm run lint` (ESLint, no error or warning); tests `npm test` (Vitest specs, no browser) and `npm run e2e` (Playwright, starts the API and dev server itself); `npm run e2e:late` is the late run (its own API with a 23:59 cutoff, so stop yours on 5080 first)
- Stop every server you start (API, `ng serve`, Playwright's): stopping a background shell on Windows leaves its child processes running, so check ports 4200 and 5080 are free afterwards, by process (`tasklist | grep -iE "CampusCanteen|node.exe"`) or `curl`, not by grepping `netstat` for `LISTENING` (this machine's `netstat` does not print it)
