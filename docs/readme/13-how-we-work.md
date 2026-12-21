*[CampusCanteen](../../README.md) · README §13 · [all chapters](../../README.md#chapters)*

# 13. How we work

## Workflow

```mermaid
flowchart LR
    I["Issue<br/>Ready"] --> B["Branch<br/>feat/place-order"]
    B --> C["Commits<br/>conventional"]
    C --> PR["Pull request<br/>template + rule IDs"]
    PR --> CI{"CI green?"}
    CI -- no --> C
    CI -- yes --> RV{"Review, optional<br/>(own PRs merge freely, D77)"}
    RV -- changes --> C
    RV -- merge --> M["Squash merge<br/>to main"]
    M --> D["Issue Done"]
```

- **Board:** [CampusCanteen project](https://github.com/users/IntCommandNew/projects/1) with columns *Backlog → Ready → In progress → In review → Done* (move your own cards; closed issues and merged PRs go to *Done* automatically); one milestone per sprint; labels `slice`, `crud`, `domain`, `ai`, `infra`, `test`, `skill`, `bug`, `docs`, `buffer`, `later`, `rule:R1`…`rule:R14`.
- **Branches:** short-lived, from `main`: `feat/<slice>`, `fix/<issue>`, `test/<topic>`, `skill/<name>`, `docs/<topic>`. Rebase on `main` before asking for review.
- **Commits:** Conventional Commits (`feat(place-order): reserve portions with concurrency check`).
- **`main` is protected:** PR only (no approval required since D77: everyone may merge their own PR; a review is welcome but optional), stale approvals dismissed on new commits, conversations resolved, linear history, no force-push, no deletion. Squash merge is the only merge method, the squash commit uses the PR title and description, and merged branches are deleted automatically. **CI is not a required check for now (D77):** until the repository moves to an organization, GitHub lets a PR merge without its checks, because hosted CI cannot run until January. By agreement, the author runs CI's steps locally before merging (the two jobs below, `Build, test, Newman` and `Frontend build, specs, end to end`) and says so in the PR; once hosted CI runs again, a PR merges only when both jobs are green. The branch does not have to be up to date with `main` first. **From the move to the organization `campus-canteen` (D79, Sprint 9 item 8)** a ruleset replaces this: both CI jobs required and one approval from the review ring (§2), with M1 and M5 able to bypass.
- **PR size:** aim for < 400 changed lines; a slice can be split into domain → handler → endpoint PRs.

## Repository configuration

| File | Purpose |
| --- | --- |
| `global.json` | Pins the .NET 11 SDK band (any `11.0.x` from `11.0.100`, newest feature band installed) so every laptop and CI build alike (D50) |
| `CodeMetricsConfig.txt` | `CA1502: 10`: with CA1502 switched on in `.editorconfig`, any method above a cyclomatic complexity of 10 fails the build (D22) |
| `Directory.Build.props` | Shared for every project: `net11.0`, nullable, implicit usings, warnings as errors, recommended analyzers, `CodeMetricsConfig.txt` as an analyzer file, and `EnforceCodeStyleInBuild` so the `.editorconfig` style rules fail the build too |
| `Directory.Packages.props` | Central Package Management: every NuGet version lives here once; FluentAssertions is pinned to `7.*`; transitive pinning, so a version here also applies where a package arrives through another one: ML.NET's and EF Core tooling's dependencies are pinned to the 11.0 line (D50) |
| `.editorconfig` | One code style for everyone (file-scoped namespaces, `var`, UTF-8, final newline); its `warning` rules are build errors |
| `.gitattributes` / `.gitignore` | Line-ending normalisation (LF in the repository, LF always for `*.sh`); ignores build output, local `*.db`, raw coverage and personal Claude files |
| `src/CampusCanteen.Api/appsettings.json` | `ConnectionStrings:Canteen` (`Data Source=canteen.db`), the `Canteen` options (time zone, order cutoff, …) and the fixed URL `http://localhost:5080` |
| `CLAUDE.md` | Process rules for Claude Code: sources of truth, README sync, the Sprint 2 skills-only rule, project rules |
| `.claude/settings.json` | Shared Claude Code permissions (build/test/git read-only allowed; force-push and every `dotnet ef` / `dotnet-ef` command denied) and the clock-guard hook |
| `.claude/hooks/forbid-system-clock.sh` | Rejects `DateTime.Now`/`UtcNow`/`Today` and `DateTimeOffset.Now`/`UtcNow` in `src/**/*.cs` the moment Claude writes them. Needs `bash` on `PATH` (Git for Windows provides it); without it the hook does not run and only CI catches a violation |
| `.github/pull_request_template.md`, `.github/ISSUE_TEMPLATE/` | PRs carry the Definition of Done; issues follow the Definition of Ready (slice, task, bug) |
| `.github/workflows/ci.yml` | The CI pipeline below, two jobs: the API (vulnerable packages, build, code style, no system clock, every test with the 100 % coverage gate, Newman twice, and the k6 order-rush HTTP load test, D72) and the frontend (vulnerable packages, build, specs, end-to-end tests), each with its coverage and load summaries on the run's page; short artifact lifetimes (D34); runs on every PR to `main` and on `main` |
| `.github/workflows/mutation.yml` | Weekly (Monday 04:00 UTC) and manual Stryker.NET mutation testing of the domain and API handlers (D71, §11); writes both Markdown reports to the run's summary page and uploads the HTML reports as `mutation-report` for 7 days (D34) |
| `.github/dependabot.yml` | Dependabot (D69, F3): every Monday, update PRs for NuGet (`Directory.Packages.props`), npm (`frontend/`) and the GitHub Actions; minor and patch updates grouped, one PR per ecosystem (the Angular packages in one group), a major one alone; at most 5 open per ecosystem; a release at least 14 days old (`cooldown`); labelled `dependencies` by Dependabot. Never proposed: `@playwright/test` (it moves with the CI image tag, D39: bumped by hand), a major Angular version (`ng update`, one at a time), FluentAssertions 8 (Sprint 2), or a major version of `xunit.runner.visualstudio`, Tailwind, TypeScript, `@types/node` or jsdom (each an upgrade of its own, taken by choice; M1, 13 Dec 2026, after the first scan proposed all five). M1 merges them like any PR |
| `.claude/skills/<name>/SKILL.md` | Our nine skills: `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman`, `angular-frontend`, `frontend-testing`, `ml-forecasting`, `code-review` (writes only `REVIEW.md`). Each has a YAML header, a *Context* section (the paths, types and README sections Claude needs, so it does not explore), rules, layout and an output example. Plus three third-party skills of design guidance for building, reshaping and critiquing the UI, each kept **unchanged** as a vendor copy with its licence (so they have no *Context* section; `angular-frontend` still sets our UI's rules): `frontend-design` (Anthropic's, from `anthropics/skills` at `41bbe19d1a1a`, Apache 2.0); `impeccable` (from `pbakaus/impeccable` at `b49177d32788`, Apache 2.0 with its `NOTICE.md`; its `scripts/` are left out, so its engine, which downloads a native binary and can install an edit hook, never runs and the skill reads `PRODUCT.md`/`DESIGN.md` directly); `ux-designer` (from `szilu/ux-designer-skill` at `342ccb82d01f`, MIT). Update one by copying a newer upstream version, never by editing it (`PROMPTS.md` entries 32 and 36) |
| `PROMPTS.md` | Log of every skill change and of runs that taught us something: what was asked, which skill ran, the result, and each skill change with its before/after, so later runs avoid earlier mistakes (D26). Sprint 2 logged every run |
| `REVIEW.md` | The `code-review` skill's review of `main` at every sprint end: the findings table and how each finding was resolved (D26) |
| `tests/.editorconfig` | Test-only analyzer exceptions, each with its reason (CA1707 off: the `Given_When_Then` names need underscores) |
| `tests/coverage.runsettings` | Coverage scope: the domain and the handlers (§11) |
| `tests/Shared/TestClock.cs` | The one `TestClock`, linked into clock-using test projects with `<Compile Include="..\Shared\TestClock.cs" Link="TestClock.cs" />` |
| `.config/dotnet-tools.json` | Local tools: ReportGenerator 5.6.3, `dotnet-ef` 11.0.0 and `dotnet-stryker` 5.2.0 (`dotnet tool restore`); ReportGenerator and `dotnet-ef` run only on the .NET versions they ship for (`rollForward: false`), so they move with the SDK (D50) |
| `frontend/package.json`, `frontend/package-lock.json` | The frontend's scripts (`npm start`: dev server with the `/api` proxy; `npm run build`: production build; `npm test`, `npm run e2e`) and its dependencies (Angular 22, D32), pinned by the lock file (`npm ci`) |
| `frontend/tsconfig*.json` | TypeScript strict, and Angular's `strictTemplates`: every template binding is type-checked at build time |
| `frontend/eslint.config.mjs` | ESLint (D69): angular-eslint's recommended rules for TypeScript and templates with its accessibility rules, and typescript-eslint's; `npm run lint` passes with no error and no warning, and CI runs it |
| `src/CampusCanteen.Api/Properties/launchSettings.json` | Run profiles: `http` (the default: what `dotnet run` and CI use, the real 10:00 cutoff) and `http-late-cutoff` (cutoff 23:59, to order for today while testing, §17) |
| `frontend/angular.json` (`test` target), `frontend/tsconfig.spec.json` | The spec runner: Angular's `unit-test` builder with Vitest on jsdom (no browser), coverage into `frontend/coverage/` (gitignored) |
| `frontend/playwright.config.ts` | The end-to-end runner: one worker, the API on a fresh temporary database with a `00:00` cutoff and the dev server started when not running; the database is deleted after the run (`e2e/global-teardown.ts`); `E2E_CHANNEL=chrome`/`msedge` uses an installed browser instead of Playwright's Chromium |
| `frontend/proxy.conf.json` | Development proxy: `/api` → `http://localhost:5080`, so the browser talks to one origin and the API needs no CORS |

Personal overrides go in `CLAUDE.local.md` and `.claude/settings.local.json` (both gitignored). Claude's memory is per machine: anything the whole team must know goes in `CLAUDE.md` or this README.

## Code generated from Claude skills

- **Sprint 2 (required by the teacher):** production and test code is generated by Claude from the skills in `.claude/skills/`; generated code is not edited by hand. A wrong result means a change to the `SKILL.md`, a re-run, and a `PROMPTS.md` entry.
- **From Sprint 3 (our choice, D26):** skills for the important, repeated work (slices, persistence, tests, reviews); small or one-off tasks are done directly, and code may be edited by hand. When a skill gives wrong output, the skill is fixed too, so the next run does not repeat the mistake, and `PROMPTS.md` says what changed and why. When a skill no longer matches the code, it is updated in the same PR, its *Context* section included.
- **Sprint end:** the `code-review` skill reviews `main` and appends that sprint's entry to `REVIEW.md`. Each finding is then fixed, with its PR number in the entry's *Resolution* table, or kept with a reason.
- A change to a skill is a PR like any other (label `skill`).

## Definition of Ready (an issue can be started when…)

- the slice name, route and rule IDs are written down;
- acceptance criteria are written as Given / When / Then;
- it has an owner, a reviewer and a sprint milestone.

## Definition of Done (a slice is done when…)

- [ ] endpoint, command/query, handler and validator exist in its `Features/` folder;
- [ ] expected errors return `Result` failures, **no exceptions for business rules**;
- [ ] every clock-dependent decision uses `TimeProvider`;
- [ ] domain and handler unit tests (`Given_When_Then`, `[Trait("Rule", …)]`) cover every rule the slice touches, and coverage stays at 100 % for domain and handlers;
- [ ] an integration test covers at least one happy path and one failure, asserting status, body and database state;
- [ ] Postman has at least 3 requests for the slice (happy path, 404/400, one edge case) plus one for every error code of the slice, each checking its status and code, and Newman passes twice on one database (`postman-newman` skill);
- [ ] if a skill gave wrong output, the skill is fixed too and `PROMPTS.md` says what changed (D26); a finding from `REVIEW.md` that this PR fixes has its *Resolution* row filled;
- [ ] CI is green (build, tests, coverage, forbidden-API check, Newman);
- [ ] reviewed and approved by the assigned reviewer;
- [ ] README / ADR updated if behaviour or a rule changed.

## CI pipeline (`.github/workflows/ci.yml`)

Runs on every pull request to `main` and on every push to `main` (and by hand, *Run workflow*), on `ubuntu-latest`; a newer push to the same branch cancels the run still going. Two jobs run in parallel; in each, the first failing step fails the job.

**Build, test, Newman** (the API):

1. `actions/checkout@v7`, `actions/setup-dotnet@v6` with the SDK from `global.json` (all actions on Node 24); `dotnet restore` and `dotnet tool restore` (ReportGenerator); then `dotnet list package --vulnerable --include-transitive`, printed in the log, and the job fails if a package has a known **high** or **critical** vulnerability (D69, F3)
2. `dotnet build` (warnings are errors, so code style and complexity above 10 fail it too)
3. `dotnet format --verify-no-changes`
4. **Forbidden-API check:** fails if `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now` or `DateTimeOffset.UtcNow` appears under `src/` (the pattern of `.claude/hooks/forbid-system-clock.sh`)
5. `dotnet test` (domain, handler and integration tests, the load test included) with coverlet; ReportGenerator builds the report, uploaded as the `coverage-report` artifact (the only shared copy: the report is not committed, D46), and writes its summary to the run's summary page; the run fails unless domain and handler coverage is **100 %** of lines and branches
6. Makes this run's development credentials (`dotnet run --project tools/CampusCanteen.Seed --no-build -- --dev-accounts`: random, each value masked in the log, D69), starts the API on a temporary SQLite file and runs the Postman collection with Newman 6.2.3 and `-g .dev-accounts.postman_globals.json`, **twice on the same database** (the collection must be re-runnable, `postman-newman` skill)
7. Installs k6 (`grafana/setup-k6-action@v1`, pinned to `2.4.0`, D72) and runs `k6 run load/order-rush.js` against that same running API (`BASE_URL=http://localhost:5080`), appending its Markdown summary (`K6_SUMMARY_MD`) to `$GITHUB_STEP_SUMMARY` and failing the job if any threshold is crossed; the API log is printed when any step fails

**Frontend build, specs, end to end** (D30, `frontend-testing` skill), in `frontend/`, inside the container `mcr.microsoft.com/playwright:v1.64.1-resolute` (D39: Chromium and its libraries come with the image; its tag equals `@playwright/test` in `package.json`):

1. `actions/setup-dotnet@v6` (the end-to-end tests start the API) and `actions/setup-node@v7` with Node 24 and the npm cache keyed on `package-lock.json`; `npm ci`; then `npm audit --audit-level=high --omit=dev` fails the job on a production package with a known high or critical vulnerability (the dev tools never reach the browser; D69, F3)
2. `npm run lint` (ESLint with angular-eslint, D69: no error and no warning), then `npm run build` (strict templates, so a template type error fails it)
3. `npm test`: the Vitest specs with a coverage summary in the log (reported, no gate); `scripts/coverage-summary.mjs` writes it to the run's summary page too, and `frontend/coverage/` is uploaded as the `frontend-coverage-report` artifact
4. `dotnet build` of the API, the run's own development credentials (`--dev-accounts`, as in the API job; the API and the tests read `.dev-accounts.json`, D69), then `npm run e2e` with the image's Chromium (nothing to install): Playwright starts the API on its own fresh database (a `00:00` cutoff) and the dev server, so it never shares data with Newman. On a failure, Playwright's HTML report and traces are uploaded as the `playwright-report` artifact
5. `npm run e2e:late`, the late run (Sprint 8 item 5): Playwright starts the API again on another fresh database with a `23:59` cutoff, so today's order can be picked up and rated; its report and traces (`playwright-report-late`, `test-results-late`) go into the same artifact

**Mutation testing (`.github/workflows/mutation.yml`, D71)** runs on its own schedule (Monday `04:00 UTC`) and by hand (*Run workflow*), never in a pull request's CI (`ubuntu-latest`, `timeout-minutes: 30`): `actions/checkout@v7`, `actions/setup-dotnet@v6` (`global.json`), `dotnet tool restore`, then `dotnet stryker` in `tests/CampusCanteen.Domain.Tests` and `tests/CampusCanteen.Api.Tests`. Both Markdown reports are appended to the run's summary page and the HTML reports are uploaded as the `mutation-report` artifact for 7 days (D34).

**Artifacts and logs (D34).** Storage for a private repository's artifacts is limited, so nothing is kept long:

| What | Kept |
| --- | --- |
| `coverage-report` and `frontend-coverage-report` (every run) | 7 days (`retention-days` in `ci.yml`) |
| `mutation-report` (weekly and manual runs in `mutation.yml`) | 7 days (`retention-days` in `mutation.yml`) |
| `playwright-report` (only when the frontend job fails) | 5 days |
| Any other artifact, and every run log | 14 days (repository setting *Settings → Actions → General → Artifact and log retention*) |

GitHub deletes an artifact when it expires, so space frees itself. Delete one sooner by hand from the run's page, or with `gh api -X DELETE repos/IntCommandNew/campus-canteen/actions/artifacts/<id>`. The npm cache is Actions *cache*, not artifact storage: GitHub evicts it on its own after 7 days unused.

Tests run in the default Debug configuration, as on our laptops, so the coverage CI measures is the coverage we measure. Building the same checks locally: README §17.

Decisions are recorded in §15 and as ADRs in `docs/adr/` (`NNN-title.md`, `NNN` = the D number: status, date, context, decision, consequences). A new decision gets both in the same PR; a decision that replaces another marks the old ADR **Superseded** and links to it. If it isn't in an ADR or this README, it wasn't decided.
