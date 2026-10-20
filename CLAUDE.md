# CampusCanteen: instructions for Claude

University team project (5 people, .NET 10). `README.md` is the full plan; read the section you need instead of guessing.

## Sources of truth

1. **Binding, never change them, always comply:** the project brief (*"5 new projects with an AI module"*, project 3 CampusCanteen) and the teacher's weekly sprint assignments, summarised in README §12.
2. **Our plan, can change:** `README.md`. If it disagrees with a binding source, the README is wrong: say so and propose the README fix.
3. If a request conflicts with the brief or the current sprint, stop and point out the conflict before doing anything.

## Keep the README in sync

Any change to behaviour, a rule, a route, an error code, the layout or a decision must update the README in the **same change**: rules in §5, routes and error mapping in §7, layout in §8.2, tests in §11, decisions in §15. Rule IDs (`R1`…) and decision IDs (`D1`…) are stable: add new ones, never renumber.

When the user hands over a new sprint assignment: add it to the §12 table and give it its own subsection (requirements summary → how it maps to our plan → who does what → deliverables), then list the other README sections it affects.

## Code generation (from Sprint 2 onward)

- All production and test code is generated from the team's skills in `.claude/skills/`. Use the skill that covers the task; if none does, say so instead of improvising.
- **Never hand-edit generated code.** If the output is wrong, fix the `SKILL.md` and generate again.
- Every run that matters gets a `PROMPTS.md` entry: what was asked, which skill ran, what changed in the skill and why.

## Hard project rules

- No `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now` or `DateTimeOffset.UtcNow` under `src/`: use `TimeProvider`. A hook enforces this.
- Only M1 creates EF Core migrations, and runs that command personally (the shared settings deny it to Claude). For a model change, describe it for an issue.
- Expected failures are `Result` errors, never exceptions.
- Synthetic data is always labelled **SYNTHETIC**.

## Team

M1 Iacob David-Gabriel (tech lead) · M2 Bîlu Melora-Cristiana · M3 Maftei Teodora · M4 Isari Andrew · M5 Georgică Dănuț-Liviu. Slice ownership and the review ring are in README §2. Address people by name or M-number; assume pronouns.

## Workflow

Branch from `main` (`feat/<slice>`, `fix/<issue>`, `test/<topic>`, `skill/<name>`, `docs/<topic>`), Conventional Commits, PR with the template, 1 approval, squash merge (README §13). Don't commit or push unless asked.

## Commands

- Build: `dotnet build`
- Test: `dotnet test`
- Run API: `dotnet run --project src/CampusCanteen.Api`
