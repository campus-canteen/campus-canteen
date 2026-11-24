# Plan: the UI overhaul (D43) and accounts (D42)

The step-by-step plan for Sprint 5 items 1 and 2 (README §12). **One step = one PR = ideally one Claude Code session.** A fresh session starts from this file: it reads *Read first* of its step, not the whole repo.

**How to use it**

- Pick the first step in the status table whose *Depends on* are all merged. Branch from a fresh `main`.
- Read only the step's *Read first* list (plus `CLAUDE.md` and `CLAUDE.local.md`, loaded automatically). The skills' *Context* sections say what exists.
- Before any UI edit, read `.claude/skills/impeccable/reference/craft-floor.md` (impeccable runs without its engine: no `impeccable` commands, Playwright takes the screenshots).
- The step's PR updates the README sections it changes (CLAUDE.md *Keep the README in sync*), ticks its row below, and adds a `PROMPTS.md` entry when a skill was changed or taught us something.
- A step that grows beyond one PR is split here first, in the same PR, so the next session sees the new steps.

## Status

| Step | Title | Depends on | Area | Status |
| --- | --- | --- | --- | --- |
| A1 | Design tokens, themes and base components | – | FE | Done (#74) |
| A2 | Routed shell, role areas and navigation | A1 | FE | Done (#75) |
| A3 | Student pages on the serving line | A2 | FE (+ `nowLocal` in the settings) | Done (#79) |
| A4 | Manager pages | A2 | FE | Done (#80) |
| B0 | Schema migrations (Sprint 5 item 5) | – | BE (M1 runs `dotnet ef`) | Done (#71) |
| B1 | Accounts: register, sign in, sign out, me | B0 | BE | Done (#72) |
| B2 | Roles on every route; the signed-in student replaces `studentId` | B1 | BE (+ the frontend's calls) | Done (#73) |
| B3 | Sign-in and register pages, guards | A2, B2 | FE | Done (#76) |
| B4a | Administrator: the TOTP second factor and staff accounts (API) | B3 | BE (M1 runs `dotnet ef`) | Done (#77) |
| B4b | Administrator: the staff accounts page | B4a | FE | Done (#78) |
| A5 | Finish: `DESIGN.md`, finish review, README §8.5, skills | A3, A4, B3 | FE + docs | Done (this PR) |

A1–A4 and B0–B2 can run in parallel. Since B3 everyone signs in through the pages and each area is guarded for its role; the temporary area switch is gone.

**Time:** Sprint 5 ends on Thu 26 Nov. Whatever is not merged by then moves to Sprint 6 whole (README risk 7); the order above is the order of value.

## Checks every step runs

- Backend steps: `dotnet build` (0 warnings), `dotnet test` with coverage at 100 % of domain and handlers, Newman twice on one database (README §17).
- Frontend steps: `npm run build`, `npm test`, `npm run e2e`; screenshots at **360 × 800, 768 × 1024 and 1440 × 900, light and dark**, of every page the step touched, looked at before the PR (a copy of the seeded `canteen.db`). Stop every server afterwards (CLAUDE.md *Commands*).

---

## A1 · Design tokens, themes and base components

- **Goal:** the D43 world as code, before any page changes: the pages keep their layout but wear the new tokens.
- **Scope:** colour tokens as CSS variables with light and dark values (steel neutrals; food colours per category: soup, main, side, dessert; separate state colours: sold out, closed, error, success), switched by `prefers-color-scheme` and a stored override; the type pair (bundled with `@fontsource`, Romanian diacritics ș ț ă î â checked, no font from impeccable's overused list without a reason); spacing, radii (tight, gastronorm) and motion tokens; `tailwind.config.js` mapped to the variables; base components in `shared/ui/`: button, input with label and error, the **pan** (a dish's container with its fill bar and "N left", the signature), chip, the window slot. D41's `cc-hero-art` and `cc-dish-art` are removed.
- **Not in it:** routing, new pages, new layouts.
- **Skills:** `impeccable` (new-work step 4 *Commit the world*, `craft-floor.md`, `colorize.md`, `typeset.md`), `ux-designer` (`references/04-visual-design.md`, `03-accessibility.md`), `angular-frontend`, `frontend-testing`.
- **Read first:** `.impeccable/surfaces/app.md`, `PRODUCT.md`, README §8.5, `frontend/tailwind.config.js`, `frontend/src/styles.css`, `frontend/src/app/shared/`.
- **Done when:** every page renders in light and dark with contrast ≥ 4.5:1 for text (checked, not guessed); the pan shows full, low and sold out without relying on colour alone; specs for the base components; README §8.5 tokens table replaced; `angular-frontend` rule 13 rewritten for D43.
- **As built:** the tokens in `styles.css` (both themes) with Tailwind's palette, radii and shadows replaced; Archivo (semi-condensed, headings and numbers) and Public Sans (Atkinson Hyperlegible Next was tried and dropped: its zero is always slashed); `shared/ui/` button, field, chip, pan and window slot; `ThemeStore` with a Device / Light / Dark switch in the header's profile menu (A2 moves it to Me); `src/styles.contrast.spec.ts` checks every pair in both themes. The window slots became one timetable column in the ticket. Still `min-width: 1080px` until A2, so the 360 and 768 screenshots scroll sideways.

## A2 · Routed shell, role areas and navigation

- **Goal:** the page map that leaves room for every role, on real routes.
- **Scope:** `@angular/router` with lazy routes: `/` (the student's today), `/week`, `/ticket`, `/orders`, `/orders/:id`, `/me`; `/manage/...` (today, menus, dishes, forecast, reports); `/counter` (placeholder: the backlog's screens); `/admin` (placeholder); `/sign-in`, `/register` (placeholders until B3). Student shell: top bar with the day and the cutoff countdown, bottom bar on phones (4 items: Menu, Week, Ticket, Me), top navigation on desktop. Staff shell: side rail on desktop, collapsible on tablet. A temporary role switch (today's header menu) chooses the area until B3. `withViewTransitions()` with reduced motion respected. The cart state survives navigation.
- **Not in it:** the new page content (A3, A4), sign-in.
- **Skills:** `ux-designer` (`references/05-information-architecture.md`, `08-mobile-ux.md`), `impeccable` (`layout.md`, `adapt.md`, `animate.md`), `angular-frontend`, `frontend-testing`.
- **Read first:** `frontend/src/app/app.component.ts`, `app.config.ts`, `features/header/`, the end-to-end tests in `frontend/e2e/`.
- **Done when:** every route reachable by link and by URL, back and forward work, the current place always visible; end-to-end flows pass on desktop and on a phone viewport (a Playwright project for 360 × 800); README §8.2 and §8.5 describe the routes.
- **As built:** `app.routes.ts` and `app.config.ts` (`withComponentInputBinding`, in-memory scrolling, `withViewTransitions` skipped under reduced motion); `features/shell/`: the student shell (top bar with today and the cutoff, top navigation from 768 px, bottom bar of four below), the staff shell (rail from 1024 px, a *Menu* drawer below, closed by navigation, Escape or the scrim), the area switch, the theme switch (moved from the old header, which is gone), a placeholder page fed by route data. New: Me, the ticket page, `/orders/:id` (the confirmation, now a page that finds the order among the student's orders); `CartStore` keeps its day, so the cart survives navigation; search moved from the header into the menu and publisher pages. `<base href="/">` added (two-level URLs loaded a blank page without it); `min-width` dropped and the existing pages' grids stack on a phone. End to end: `navigation.e2e.ts`, projects *desktop* and *phone* (the publisher's flow on desktop only until A4's tablet). **Not done, for A3:** the cutoff *countdown*: the settings response has no current time and the UI may not read the browser's clock (D31), so the top bar names the cutoff; a countdown needs the API to return its `now` (a backend change).

## A3 · Student pages on the serving line

- **Goal:** the student's flow in the D43 design, phone first.
- **Scope:** today's menu as the serving line (pans grouped by category, search, sold out and closed states); the pickup windows as a timetable column with capacity; the ticket (bottom sheet on phones, side panel on desktop) with the cutoff countdown; the confirmation; My orders with cancel until the cutoff; the week view (the next published menus, D11). Every refusal still from the API's error code.
- **Skills:** `impeccable` (`craft-floor.md`, `clarify.md`, `harden.md`), `ux-designer` (`07-forms-and-inputs.md`, `09-ux-writing.md`), `angular-frontend`, `frontend-testing`.
- **Read first:** `features/menu/`, `features/cart/`, `features/confirmation/`, `features/orders/`, `core/state/cart.store.ts`, `core/time/canteen-time.ts`.
- **Done when:** the student end-to-end flow passes on phone and desktop; empty, loading, error, sold-out and closed states each have a spec; screenshots checked at the three sizes in both themes.
- **As built:** M1 chose to add the API's time (24 Nov): `GetCanteenSettings` returns `nowLocal` (`CanteenClock.NowLocal`, to the second; README §7 row 19, ADR-031 *Addendum*), and `CanteenClockStore` counts down to today's cutoff from it with elapsed time only (`ELAPSED_MS`, `performance.now()`), asking the API again at zero; the top bar shows it as a `timer`, the ticket as its cutoff line (`orderDeadline`); a later day names its cutoff. The menu is the serving line: day chips, the cutoff line, search, pans grouped by category (`serving-line.ts`: soup, main, side, dessert, then any other; by name), sold-out and closed states; `?day=` chooses the day. **The ticket:** on a desktop the menu's side panel; on a phone or tablet a ticket bar above the bottom bar opens `/ticket`, now a full ticket page (the cart day's live windows, *Place pre-order*) instead of a bottom sheet: the bottom bar's Ticket is already in thumb reach, and a sheet would have duplicated the page and needed its own focus trap. The window chosen lives in `CartStore`, so it survives moving between the menu and the ticket. `/week` is `WeekPageComponent` (every published day with its state, dishes by category with *N left* or *Sold out*, a link to order it). My orders and the order page read the shared clock. Found on the way: `Order.OrdersClosed` and `Order.CancelWindowClosed` messages hardcoded *10:00* (now without the time); the 768 px top bar overflowed with the long countdown (long form from 1280 px); the ticket page showed *Your ticket* twice (the panel's heading is screen-reader only there). End to end: the order flow places the order from the ticket page on a phone (`openTicket`), and a new week-page test.

## A4 · Manager pages

- **Goal:** the manager's working screens: calm, dense, clear.
- **Scope:** a today page (orders per window, portions left per dish, sold-out dishes); dishes (list, create; edit and deactivate where the API has them); publish a menu; the forecast (the 5 working days, a suggestion, R10); the day report. The same API calls as today's publisher page, split into pages.
- **Skills:** `impeccable` (`operate.md`, `layout.md`), `ux-designer` (`18-data-visualization.md`, `21-data-tables.md`), `angular-frontend`, `frontend-testing`, `dataviz` for the forecast chart.
- **Read first:** `features/publisher/`, `core/api/`.
- **Done when:** the publisher end-to-end flow passes on desktop and on a tablet viewport; specs per page.
- **As built:** `features/manage/` replaces `features/publisher/`: **Today** (`/manage`, `TodayPageComponent`) reads today's report (`GetDailyReport` for the API's today) with the dishes (`getAll()`, for category and price): the totals, one grid of pans in serving-line order (a heading per category left single pans alone on wide rows, and each pan already names its category), the sold-out dishes named, the windows as `WindowLoadComponent` rows (*12 of 20*, *Full, 20*), the time left from `CanteenClockStore`, *Refresh*; no menu today (`DailyMenu.NotFound`) is an empty state linking to Menus. **Menus** (`MenusPageComponent`): publishing only, the active dishes grouped by category, the forecast as one hint line linking to Forecast (no forecast is said, never an error). **Dishes** (`DishesPageComponent`): every dish, add, edit in the row, deactivate or reactivate, delete after a second click (*Delete for good?*); `MenuItemsApiService` gained `getAll()`, `update()`, `delete()`; `MenuItem.InUse` and `MenuItem.NotFound` got messages. **Forecast** (`ForecastPageComponent` with `ForecastChartComponent`): bars in HTML, not SVG, so labels keep their size; one series, so no legend, a number on each bar, the range as a whisker, the same values as a table. **Reports** (`ReportsPageComponent` with `DayReportComponent`): today's on open, any date after; tables from 1024 px, cards below. No backend change. End to end: the publisher flow across the pages and a second test (Today, Forecast, a dish deactivated, reactivated, deleted), on **desktop** and a new **tablet** project (768 × 1024). Found on the way: with the tablet the run needed 8 of the 14 free menu days, so a second run on one database failed; the publisher test now deletes the menu it published (`deleteMenu` in `e2e/support/api.ts`). The `Menu` button of the staff top bar is matched with `exact: true` (it also matched *Publish daily menu*).

## B0 · Schema migrations (Sprint 5 item 5)

- **Goal:** EF Core migrations replace `EnsureCreated` (D23), so accounts arrive as a migration.
- **Scope:** Claude prepares the code (`Program.cs` applies migrations at start, the design-time factory if needed, tests' database creation); **M1 runs `dotnet ef migrations add Initial` personally**; README D23 and §17 updated.
- **Skills:** `efcore-sqlite-repositories`, `integration-testing`.
- **Read first:** `src/CampusCanteen.Api/Program.cs` (line ~45), `src/CampusCanteen.Infrastructure/` DbContext, ADR-023.
- **Done when:** a fresh clone creates the database from the migration; all tests and Newman pass.

## B1 · Accounts: register, sign in, sign out, me

- **Goal:** accounts exist; nothing is enforced yet.
- **Scope:** decide and record in ADR-042 the mechanism (recommendation to weigh: ASP.NET Core Identity's password hasher with an HTTP-only, SameSite cookie, which suits a same-origin SPA behind the dev proxy, against bearer tokens); an `Account` with email, password hash and role; `POST /api/v1/accounts/register` (students only), `POST /api/v1/auth/sign-in`, `POST /api/v1/auth/sign-out`, `GET /api/v1/auth/me`; seeded staff accounts (SYNTHETIC, development passwords in configuration, never in code); error codes as `Result` errors (README §7); the model change described for M1's migration.
- **Skills:** `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman`.
- **Read first:** README §5, §7, §15 D42; `Features/Orders/` as the pattern; ADR-042.
- **Done when:** register, sign in, me and sign out work end to end with tests and Postman requests for every error code; ADR-042 completed.

## B2 · Roles on every route

- **Goal:** the API enforces D42's roles.
- **Scope:** authorization policies per group (student, manager, counter staff, administrator); the student's id comes from the signed-in account, not the route or body (`/students/{id}/orders` becomes `/me/orders` or similar, decided here); 401 and 403 in the error mapping; the Postman collection signs in per folder; integration tests sign in.
- **Skills:** `cqrs`, `integration-testing`, `postman-newman`, `unit-testing`.
- **Read first:** every `*Endpoints.cs` under `Features/`, README §7, the Postman collection's folder layout.
- **Done when:** every route has a policy, tests prove 401 and 403 per role, Newman green twice; README §7 and D10/D42 text agree.
- **As built:** `GET /api/v1/me/orders`; a policy per role in `Policies.cs`, sign-in required on the route groups; pickups and no-shows counter staff only; the administrator only reads; another student's order is a 404 (ADR-042 *Roles on every route*, R16). It also took the frontend's minimum (no `studentId`, `/me/orders`, `StudentIdentity` removed, e2e tests signed in through the API) so CI's end-to-end job stays green.

## B3 · Sign-in and register pages, guards

- **Goal:** the frontend uses accounts.
- **Scope:** the student's sign-in and register pages, the staff sign-in page(s) (one or per role, as ADR-042 decides); route guards per area; an HTTP interceptor for 401 (back to sign-in); the temporary role switch removed (`StudentIdentity` already went in B2); Me shows the account and sign-out; the end-to-end tests sign in through the pages instead of the API.
- **Skills:** `ux-designer` (`07-forms-and-inputs.md`, `03-accessibility.md`), `impeccable` (`onboard.md`, `clarify.md`), `angular-frontend`, `frontend-testing`.
- **Read first:** ADR-042 (*Roles on every route*), `e2e/support/api.ts` (how the tests sign in today), the routes from A2.
- **Done when:** end-to-end flows register a student, sign in and order; staff sign in to their areas; a student cannot open `/manage`.
- **As built:** M1 chose **three pages** (ADR-042 *Sign-in pages*): `/sign-in` (students), `/staff/sign-in` (manager and counter staff), `/admin/sign-in` (administrator), one `SignInPageComponent` with the page in the route's data; an account on another kind's page is signed out again and pointed to its own. `/register` signs in right after registering. `core/auth/access.ts`: `areaGuard(role)` on each area, `signedOutGuard` on the four pages, `signInEndedInterceptor` (a 401 outside `/auth/` ends the session and opens the area's sign-in with `?next=` and `reason=ended`); `SessionStore` asks `GET /auth/me` once and keeps the account in memory; `AccountCardComponent` (name, email, *Sign out*, which empties the cart) in Me and the staff rail; the area switch deleted. Found on the way: tapping the current page in the staff drawer left it open (same URL, no navigation event); every rail link now closes it. End to end: new `accounts.e2e.ts`, and every flow signs in through the pages (`e2e/support/auth.ts`); the API sign-in stays only for arranging data. Not done: the administrator's extra sign-in data (B4).

## B4 · Administrator

Split in two by M1 (24 Nov 2026): B4a the API (with the sign-in pages' part, so CI stays green), B4b the staff accounts page.

### B4a · The second factor and staff accounts (API)

- **Goal:** the administrator's extra sign-in data and staff account management, in the API.
- **Scope:** decide the extra data in ADR-042 (to weigh: a TOTP second factor against a separate admin code); create, deactivate and change the role of staff accounts; the model change described for M1's migration.
- **Skills:** `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman`.
- **Done when:** tests and Postman cover it; Newman green twice.
- **As built:** M1 chose a **TOTP** code (RFC 6238, `Api/Common/Auth/TotpCodes.cs`, hand-written on `TimeProvider`, tested against the RFC's vectors), the **staff only** (manager and counter staff; students and administrators are a 404 on the staff routes) and **sessions that end at the next request** (`SessionCheck` on the cookie's `OnValidatePrincipal`). `Account` gained `IsActive`, `TotpSecret`, `ParseStaffRole`, `ChangeStaff`; `SignIn` takes `code` (`Account.CodeRequired`, R17); `GetStaffAccounts`, `CreateStaffAccount`, `UpdateStaffAccount` under `/api/v1/accounts/staff` with the `Administrator` policy (R18); migration `AdminAccounts` (M1). The SYNTHETIC development administrator's secret is in `appsettings.Development.json`; Newman computes `{{adminCode}}` in the collection's pre-request script. Replay protection left out on purpose (ADR-042 *Administrator*). **Also taken in** (as B2 did, so CI's end-to-end job stays green): the code field on `/admin/sign-in`, `Account.CodeRequired` on the student or staff page pointing to `/admin/sign-in`, and `e2e/support/totp.ts`. Found on the way: `IsActive`'s database default made inserts `INSERT … RETURNING`, which locked the file database under the load test's parallel inserts (now `ValueGeneratedNever`; `PROMPTS.md` 43); a deleted account's `GET /me` is now 401, its session ended.

### B4b · The administrator's pages

- **Goal:** the administrator manages the staff accounts in the UI.
- **Scope:** `/admin` lists the staff accounts (`GET /api/v1/accounts/staff`) with create, change role, deactivate and reactivate (routes 25 and 26); every refusal through `problemMessage` (`Account.RoleNotStaff`, `Account.EmailTaken`, the `Account.*` validation codes, `Account.NotFound`). The sign-in with the code is already done (B4a).
- **Skills:** as B3 (`ux-designer` `07-forms-and-inputs.md`, `21-data-tables.md`; `impeccable`; `angular-frontend`; `frontend-testing`).
- **Read first:** ADR-042 *Administrator*, README §7 routes 21 and 24–26, `features/auth/`, `e2e/support/auth.ts`.
- **Done when:** the admin end-to-end flow (sign in with the code, create a staff account, deactivate it, and that account is refused at `/staff/sign-in`) passes on desktop and phone; README §8.5 and the `/admin` row of *Pages and areas* describe the page.
- **As built:** `features/admin/StaffAccountsPageComponent` at `/admin` (the rail's one link is now *Staff accounts*): the add form (role as two chips) above the list; a semantic table from 1280 px and a card per account below it, two side by side from 768 px (a table at 768 broke the emails mid-word); per row a role switch and *Deactivate* / *Reactivate*, no confirmation (undone in the same row). `Account.EmailTaken` and `Account.NotFound` get page-specific messages (the app-wide ones speak to someone signing in); `Account.RoleNotStaff` got its message. `AccountsApiService` `getStaff`, `createStaff`, `updateStaff`. Found on the way: the authenticator code field fell back to the browser's monospace; it now uses the display face like every number. End to end: new `admin.e2e.ts` on desktop and phone.

## A5 · Finish

- **Goal:** close the overhaul the way impeccable asks.
- **Scope:** `DESIGN.md` written from the built design (impeccable `document.md`, run without its engine); a finish review against `.impeccable/surfaces/app.md` from fresh screenshots (a fresh session, not the build session); its fixes; README §8.5 rewritten (and the D41 note removed); `angular-frontend` and `frontend-testing` *Context* sections true; `PROMPTS.md` entry.
- **Done when:** the review's verdict is *ship*, and `DESIGN.md` and README §8.5 describe what is built.
- **As built:** the review ran on 110 screenshots (every page, 360, 768 and 1440 px, light and dark; a fresh session). Six findings, all fixed: the staff rail's current page lost its text under the pointer (hover now applies only to the other links); "Menu for Today", "Lunch on Today" and "until 23:59 on today" became "Today’s menu, …", "Lunch today, …" and "until 23:59 today"; on My orders the status is a label, not a button lookalike, and *Cancel order* no longer wraps; dish names wrap on the ticket instead of being cut (the cut hid "(SYNTHETIC)"); the sign-in pages name CampusCanteen on a phone too (`BrandComponent` `compact`); the window slot's marks stay on one row at 360 px. Verdict **ship**. Left as they are: full-page shots draw the sticky bars mid-page (the shot, not the page); a long email breaks mid-word on Me (real addresses are shorter); `/counter` is still a placeholder (backlog). `DESIGN.md` written from the code with `document.md` (no `.impeccable/design.json` sidecar: nothing reads it here); README §8.5's design part summarises it and the D41 note is gone; ADR-043, D43 and `PRODUCT.md` (the administrator's code is decided) updated.
