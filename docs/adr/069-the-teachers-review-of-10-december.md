# ADR-069: The teacher's review of 10 December: transport, lint, dependencies, credentials, documentation

- **Status:** Accepted
- **Date:** 2026-12-11 (Sprint 8, item 9)
- **README:** §15 D69 · §12 Sprint 8 (item 9) · `REVIEW.md` (*Teacher's review · 2026-12-10*) · later §7, §8.5, §11, §13, §17 and `CLAUDE.md` in the items' PRs

## Context

The teacher reviewed `main` at `d78c26d` on 10 Dec 2026 and gave **9.0 / 10** (88 / 100, grade A), with no Critical finding, 3 Major and 8 Minor. To reach 9.5, the review asks for HTTPS enforced, ESLint on the frontend, dependency scanning in CI, and a coverage report that can be checked from outside the team. The findings, and what we do with each, are in `REVIEW.md`.

Most findings are code changes inside rules we already have. Five of them change how the project is built, run or documented, so they need a decision:
- HTTPS outside Development;
- a linter for the frontend;
- dependency scanning;
- where the development credentials come from;
- how the documentation is laid out.

## Decision

Chosen by M1 on 11 Dec 2026: **every finding is fixed in Sprint 8**, as items F1–F9, which the teammates pick. Each item is authored by the teammate who takes it (finding MAJ-03). Of those items:

- **F1, HTTPS outside Development (MAJ-01):**
  - an `http://` request is redirected to HTTPS, and HTTPS answers carry `Strict-Transport-Security`;
  - the sign-in cookie is `Secure` always;
  - behind a reverse proxy, the forwarded scheme is trusted only from proxies named in configuration.
  Development keeps `http://localhost:5080`, so the dev server, the end-to-end tests and Newman are unchanged.
- **F2, ESLint on the frontend (MAJ-02):** `angular-eslint` with the recommended TypeScript, template and accessibility rules, and the `cc` prefix. `npm run lint` must pass with no errors or warnings, and CI runs it. Every component subscription ends with its component (MIN-04).
- **F3, dependency scanning (MAJ-02):**
  - Dependabot for NuGet, npm and GitHub Actions, weekly and grouped; Playwright moves only with its CI image (D39);
  - CI fails on a high or critical vulnerability (`dotnet list package --vulnerable --include-transitive`, `npm audit --audit-level=high --omit=dev`);
  - every run shows the backend and frontend coverage summaries on its page, and uploads both reports (D34's retention unchanged; the backend report was already uploaded).
- **F8, development credentials (MIN-08):** no staff password or TOTP secret in a tracked file. They are generated once per machine into a gitignored file, and randomly for every CI run. The API, Newman and the end-to-end tests read them from there. The design is confirmed by M1 when the item starts.
- **F9, the documentation (MIN-07):**
  - `README.md` becomes a short front page;
  - its sections move to `docs/readme/`, **keeping their numbers**, so "README §5" still names one place;
  - each sprint gets its own file in `docs/sprints/`, and `PROMPTS.md` its entries by sprint in `docs/prompts/`;
  - rule, decision, route and use-case IDs are unchanged.
  It is the last of the items, merged on a day with no other PR open.

The other items (F4–F7: the report readers' tests and queries, parameter records and naming, the frontend's most complex functions, tests for the adapters and repositories) change code within the existing rules and need no decision.

**Kept, with reasons** (also in `REVIEW.md`):
- the service-locator and catch-all signals: false positives, as the teacher confirmed;
- console output in Seed, Evaluate and `check-i18n.mjs`: command-line tools;
- the attribute selectors `button[ccButton]` and the like: consistent on purpose;
- `DishRating.Liked`: part of the API's contract and a column;
- no Dockerfile: a hosted deployment is out of scope.

## Consequences

- The API is safe to deploy behind TLS as it is. The frontend is held to a lint gate like the backend's analyzers. A vulnerable package fails CI. The coverage can be checked from any run's page.
- Every developer runs one command to generate their development credentials after F8. README §17 and the demo guide say so.
- After F9, links into the README change. Section numbers and IDs don't, so the code's `README §N` comments stay true.
- MAJ-03 (the work of one member) is answered by who does the items, not by a rule. The README's ownership tables are unchanged.
- **D34**, **D39** and **D46** are unchanged; F3 only shows what CI already builds.

## As built

*Each item's PR adds its paragraph here: F1, F2, F3, F8, F9.*

**F1, HTTPS outside Development (MAJ-01).** `Common/HttpsSetup.cs` decides once at startup whether HTTPS is required: `Security:RequireHttps` when set, otherwise everywhere but Development. Where it is, the pipeline starts with `UseHsts` (180 days; ASP.NET Core leaves `localhost` out) and `UseHttpsRedirection` (307), and the sign-in cookie's `SecurePolicy` is `Always` instead of `SameAsRequest`. The redirect's port is bound from `HttpsRedirection:HttpsPort` (443 in `appsettings.json`): the middleware reads only `HTTPS_PORT(S)` and the server's addresses by itself, and the first test run showed it redirecting nothing without the binding. `UseForwardedHeaders` runs first, only with `ForwardedHeaders:Enabled`, and believes only `ForwardedHeaders:KnownProxies` and `KnownNetworks`: the defaults' loopback is cleared. **The `Testing` environment:** the integration tests run in `Testing`, not Development, so the switch is a setting rather than an environment check, and the tests' base factory sets it to `false` (their test server speaks plain HTTP); the six HTTPS tests put the deployed default back (`CanteenApiFactory.HttpsAsDeployed`, an empty value) on a host running as Production, and one checks that Development still redirects nothing, sends no HSTS and keeps a cookie that is not `Secure`. Development, Newman and the end-to-end tests are unchanged.

**F2, ESLint on the frontend and every subscription torn down (MAJ-02, MIN-04).** `frontend/eslint.config.mjs` (ESLint 10.16.0, angular-eslint 22.8.0, typescript-eslint 8.74.0, `@eslint/js` 10.0.1, pinned) applies `@eslint/js` and typescript-eslint's recommended rules and angular-eslint's `tsRecommended` to TypeScript (`src/` and `e2e/`), and its `templateRecommended` and `templateAccessibility` to the templates. Component selectors start with `cc`; the base components that keep a native element (`button[ccButton]`, `table[ccTable]`, `button[ccReveal]`, …) say so on the line of their selector; `@typescript-eslint/no-non-null-assertion` is an error outside tests. No recommended rule is off. Two template rules are configured, not disabled: `elements-content` counts `ccReveal` and `ccWindowSlot` as content (those buttons write their own), and `label-has-associated-control` is silenced on `cc-field`'s one `<label>`, which wraps the input projected into it, which the rule cannot see. The first run found 56 problems, all fixed in the code: 7 non-null assertions narrowed with a local, test stubs named `…Component`, the chart choice's arrow keys on its radios rather than on the group, three invisible characters (a byte-order mark and no-break spaces) written as escapes, two unused values and a needless assignment. `npm run lint` runs `--max-warnings 0`, and CI runs it after the install. **Subscriptions:** every component subscription ends with its component, one pattern, `.pipe(takeUntilDestroyed(this.destroyRef))` as the last step before `subscribe` (47 calls in 22 components, chained and nested reads included); the router streams already did. A request on its way when the page is left is cancelled, and two specs prove it. The root stores (the clock, the cart) live as long as the app and are unchanged. **Naming:** `from` / `to` and `on` became `startTime` / `endTime`, `firstStart` / `lastEnd`, `onMenu` and `offered`, `created` and `scheduled` became `isCreated` and `isScheduled`, and `countUp` and the counter's `act` take an options object. The moderate `npm audit` finding in `css-what` (through `@angular/build`) was already on `main` and is left to F3.

**F3 (dependency scanning, the coverage visible; M5, 12 Dec 2026).** `.github/dependabot.yml` proposes updates every Monday for NuGet (`/`, which finds `Directory.Packages.props`), npm (`/frontend`) and the GitHub Actions: minor and patch grouped into one PR per ecosystem (the Angular packages and `angular-eslint` in a group of their own), majors one by one, at most 5 open, and only releases 14 days old (`cooldown`; security updates are not held back). Three things Dependabot never proposes, each with its reason in the file: `@playwright/test`, which must equal the CI image tag (D39), so both are bumped by hand in one PR; a major Angular version, which goes through `ng update` one step at a time; FluentAssertions 8 (Sprint 2: 7.x stays). The first scan (13 Dec) also proposed five majors, `xunit.runner.visualstudio` 4, Tailwind 4, TypeScript 7, `@types/node` 26 and jsdom 31; M1 closed them and their majors are ignored too, each an upgrade of its own to take by choice. It applies its own default labels (`dependencies`): naming the label in the file would need it created first, a repository setting. CI fails on a **high or critical** vulnerability: the API job reads the output of `dotnet list package --vulnerable --include-transitive` (the command exits 0 whatever it finds; the output stays in the log), the frontend job runs `npm audit --audit-level=high --omit=dev` (production packages only: the build, test and lint tools never reach the browser). On 12 Dec both found nothing high or critical; the full `npm audit` showed one moderate finding in a build tool (`css-what` 8.0.0 under `@angular/build` → `beasties`), fixed here by `npm audit fix` to 8.1.0 in the lock alone, so `npm audit` is at 0 again. Coverage: ReportGenerator also writes `MarkdownSummaryGithub`, appended to the run's summary page; the specs' coverage adds Vitest's `json-summary` reporter (`angular.json`), which `frontend/scripts/coverage-summary.mjs` turns into a table on the same page, and `frontend/coverage/` is uploaded as `frontend-coverage-report`, 7 days like `coverage-report` (D34 unchanged). The frontend's coverage stays reported, not gated (D33).
