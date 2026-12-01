---
name: frontend-testing
description: Writes and runs the CampusCanteen frontend tests in frontend/ - Vitest unit and component specs on jsdom (ng test, no browser), with HttpTestingController instead of a server, and Playwright end-to-end tests in frontend/e2e that drive the real UI against the real API and stay re-runnable on one database. Covers the tools and versions, file layout and naming, Arrange-Act-Assert, what each kind of test must assert, the canteen clock in tests, re-runnable data, and how to run and verify. Use when a frontend page, component, service or helper is added or changed, when an API change alters what the UI shows, or when frontend tests fail.
---

# frontend-testing: specs for the logic, Playwright for the flows

Two kinds of tests, each for what it is good at:

| Kind | Proves | Runs against | Command (in `frontend/`) |
| --- | --- | --- | --- |
| **Spec** (`*.spec.ts`, Vitest on jsdom) | one helper, store, service or component behaves: what it renders, what it disables, which request it sends, which message it shows | no server: `HttpTestingController` answers | `npm test` |
| **End to end** (`e2e/*.e2e.ts`, Playwright) | a whole user flow works through the real UI, the real API and SQLite | the API on `:5080` and the dev server on `:4200` | `npm run e2e` |

The backend's tests stay in the `unit-testing` and `integration-testing` skills; nothing here replaces them. The UI holds no business rule (`angular-frontend`), so a spec never re-tests a rule the API owns: it tests that the UI shows what the API returned.

## Context (read this instead of exploring)

- **Specs (D33):** Angular's `@angular/build:unit-test` builder with **Vitest 5.0.5** on **jsdom 30.1.3** (no browser) and `@vitest/coverage-v8` 5.0.5, all exact; the build configuration `testing` in `angular.json`; `tsconfig.spec.json` with `vitest/globals` (so `describe`, `it`, `expect`, `beforeEach`, `afterEach` need no import). The app is **zoneless** (no `zone.js`, D33). `npm test` runs once with coverage into `frontend/coverage/` (gitignored); `npm run test:watch` re-runs on save. Karma, Jasmine and `@angular/platform-browser-dynamic` are gone.
- **End to end:** `@playwright/test` **1.64.1** (exact; 1.52 had a high-severity advisory: browser downloads without certificate checks) in `e2e/`, `playwright.config.ts`. Its `webServer` starts the API on a fresh temporary SQLite file with `Canteen__OrderCutoffLocal=00:00` (so today is always closed and the next days always open, whatever the hour; the path is chosen once into `E2E_DATABASE`, because workers load the config again, and `e2e/global-teardown.ts` deletes the file after the run: a new setting that creates a file needs the same cleanup) and `npm start`; it reuses servers already running on `:5080`/`:4200` outside CI. Browser: Playwright's Chromium (`npx playwright install chromium` once), or an installed one with `E2E_CHANNEL=chrome` / `msedge`. **Bumping `@playwright/test` means bumping the CI image tag (`mcr.microsoft.com/playwright:v<same version>-resolute` in `ci.yml`) in the same PR** (D39): the image's browser must be the build that version expects.
- **Specs today:** 815, in 52 files (end to end: 18 tests, 36 runs and 1 skipped), about 12 s: one per component, store and helper; `app.routes.spec.ts` opens every URL with `RouterTestingHarness` and checks the shell and page shown (the pages' requests stay unanswered there); a component with `routerLink` needs `provideRouter([])`, a shell or page that depends on the URL is tested through `RouterTestingHarness` with stub child routes; `shared/ui/controls.spec.ts` for the button, field, chip and `foodTone`, and its own spec for the pan and the window slot (each state in words, `aria-*` and the bar's width, not classes, except a food colour, which only a class expresses); one `core/api/api-services.spec.ts` for the eight thin HTTP services (each method's route and parameters); and `src/styles.contrast.spec.ts`, which reads both themes from `styles.css` with `node:fs` (hence `@types/node` and `"node"` in `tsconfig.spec.json`) and asserts every text pair at 4.5:1 and every fill, control border and focus ring at 3:1 (59 cases; token names may hold digits, `chart-1`). **Charts, motion and exports (D51, UI1):** the option builders are pure functions tested on a theme whose every token is a recognisable colour (`chart-options.spec.ts`: series, values, colours, corners, the summary sentence and the legend items; the legend's HTML is `chart.component.spec.ts`'s); `cc-chart` and `cc-kpi` get a fake through `CHART_FACTORY` (record `setOption`, `dispose`), and `echarts.spec.ts` draws every builder once with the real ECharts into a jsdom element (`clientWidth`/`clientHeight` defined) to prove each series and component is registered. ECharts' option type is an index signature under `strict`: read `options['series']`, not `options.series`. A page with charts provides a do-nothing `CHART_FACTORY` and reads each chart's numbers from its `aria-label` (the spec's summary) and its tables; a page's *Export CSV* is tested by providing `SAVE_FILE` as a fake that records `{ fileName, blob }` and comparing `blob.text()` split on `\r\n` with the header and rows (Reports and Forecast, UI3); a page that refreshes itself is tested with `vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval'] })` and `vi.advanceTimersByTime` (Today, UI2). `REDUCED_MOTION` is true in jsdom (no `matchMedia`), so a spec never waits for a frame; a spec of motion provides a `signal(false)` and fakes the frames with `vi.useFakeTimers({ toFake: ['requestAnimationFrame', 'cancelAnimationFrame', 'performance'] })`, or passes `countUp` a hand-run `FrameScheduler` (`counted` and `arrived` take one too: give each its own, since one hand-run scheduler holds a single waiting frame, `motion.spec.ts`). `arrived()` reads `REDUCED_MOTION` when the component is created, so a motion spec sets the signal **before** `TestBed.createComponent` (UI5's first hero spec created the fixture in `beforeEach` and saw no motion). The ticket's print is asserted by its `data-printed` attribute, a KPI's pulse by `data-pulse` (cleared by an `animationend` event the spec dispatches). Exports: `downloadCsv` and `cc-export-csv` save through a fake `SaveFile` (`SAVE_FILE`); `Blob.text()` drops the byte-order mark while decoding, so a spec of the BOM reads the bytes (`TextDecoder` with `ignoreBOM: true`, or the first three bytes). A page's export in e2e is Playwright's `download` event, through `saveCsv(page, control)` and `exportOf(page, '<table frame label>')` in `e2e/support/download.ts` (EX2: the name, then the file's header and a row against the table). A blob download's refusal is read back from its blob with a real `Blob.text()`, which no fake timer or `whenStable` waits for: wait for the message with `vi.waitFor(() => { fixture.detectChanges(); expect(...) })` (EX2's first run failed on this). A page that holds a child section with its own requests (the administrator's page and `cc-forecast-log`) replaces it with a stub in its spec (`TestBed.overrideComponent`), and the child has its own spec. Coverage is reported, not gated (statements 99 %, branches 93 %).
- **The countdown in specs:** `CanteenClockStore` is tested with `vi.useFakeTimers()` and `{ provide: ELAPSED_MS, useValue: () => elapsed }`, moving both together; every other spec only sets `nowLocal` in `settings()` (default `09:30:00`, cutoff `10:00:00`) and reads the countdown once.
- **Helpers:** `src/testing/dom.ts` (UI4: `words(element)`, `cellWords(row, 'td' | 'th')`, and for *Export CSV* `recordSaves(saved)` as the `SAVE_FILE` fake and `csvLines(file)`; older specs still carry their own `words`), `src/testing/api-fakes.ts` (builders for API records: `settings()` (with `nowLocal`), `product()`, `dish()`, `menu()`, `entry()`, `slot()`, `placedOrder()`, `studentOrder()`, `dayOrder()` (an order at the counter), `report()`, `forecast()`, `account()`, `staffAccount()`, `problem(code, status)` (returns `{ body, init }`: answer with `flush(p.body, p.init)`, never `flush(p, {...})`, which sends no code); a page that loads more than one thing answers every request in each spec's setup, or `http.verify()` fails), `e2e/support/api.ts` (calls the API from a test to arrange data: `signInAsManager`, `freeMenuDates`, `createDish`, `publishMenu`, `deleteMenu`, `settings`; `staff`, the seeded accounts), `e2e/support/auth.ts` (signs in through the pages: `registerNewStudent`, `register`, `fillSignIn`, `signInThroughPage(page, 'student' | 'staff' | 'admin', account)`, `signOut(page, 'student' | 'staff')`; `fillSignIn` types the administrator's `code` when given and shows it with *Show code*; `register(page, student, confirm)` types *Confirm password* too, `confirm` differing to check the mismatch. Labels there are matched with `exact: true`: `getByLabel('Password')` also matches *Confirm password* and the reveal button's *Show password*, item 10), `e2e/support/totp.ts` (`totpCode(staff.admin.totpSecret)`, the administrator's authenticator code of now, R17), `e2e/support/nav.ts` (moves the way a person does on the test's viewport: `goTo(page, 'Ticket')` uses the visible Student navigation and reaches My orders through Me on a phone; `openTicket(page)` opens the ticket with its windows: nothing on a desktop (the menu's side panel), the ticket bar below 1024 px ("Ticket, …" or, while an order is changed, "Changing order, …"); `goToStaffPage` opens the rail's *Menu* first below 1024 px, matched with `exact: true`, since *Publish daily menu* also contains "menu"). **Guarded routes in specs:** set the session before navigating (`TestBed.inject(SessionStore).signedIn(account({ role }))`, or `.ended()` for nobody), so the guards ask the API nothing; a spec of the guard's own request starts the navigation, answers `/api/v1/auth/me` inside `vi.waitFor`, then awaits it. **Projects:** `desktop` (1600 × 1000) runs every flow, `phone` (360 × 800, `isMobile`, touch) all but `publisher`, `tablet` (768 × 1024, touch) only `publisher` and `counter` (the manager's area, A4, and the counter's, C2); a new flow runs on desktop and phone, and a staff area's on the tablet too. **Today is always closed in e2e** (the 00:00 cutoff) and the API hands an order out only on its own day, so no order for today exists there: the counter's e2e test checks its sign-in and empty states, and handing out is the page's specs (chosen by M1, C2). **Free menu days are a budget:** `freeMenuDates` looks 14 days ahead (what a student sees), and every run on every project that publishes takes days, so two runs on one database fit only if a run takes at most 7. Adding the tablet project made it 8 and the second run failed; the publisher test now gives its day back with `deleteMenu` in an `afterEach`, and so does the order change test, which cancels its order first (a menu with a reservation cannot be deleted). The copy test (CP1) holds two days at once and deletes both in the UI, with the `afterEach` giving back any it still holds. "Twice on one database" means a **fresh** one: a database that already took a run and a few single-test reruns ran out of free days on the second full run (CP1's first try), which is the budget, not a bug. A new test that publishes does the same, or shares a day another test already took. Link names are matched with `^Name` (`Me` would also match `Menu`; the Ticket link reads "Ticket, 1 dish"). A wait for "either answer" targets what only the answer renders (`getByRole('alert').filter(...).or(getByText('History read', { exact: true }))`), never a pattern on page text: `/…|working days, /` also matched the Forecast page's intro and failed in CI with a strict-mode violation, while locally the intro was alone on screen when it checked (A4).
- **Screenshots** (each UI step's three sizes, light and dark): a temporary `e2e/shots.tmp.e2e.ts` run with `npx playwright test e2e/shots.tmp.e2e.ts --project=desktop` against servers you started, each shot in its own `browser.newContext({ viewport, colorScheme, reducedMotion: 'reduce' })`, then deleted. Move between pages by links (`goTo`), never `page.goto`: a load starts the app again and empties the cart, which lives in memory (A3's ticket shots came out empty). Wait for a page's content with `exact: true`: `getByText('Pickup window')` also matched "Loading the pickup windows…". Reduced motion skips the View Transitions: without it a frame of the previous page showed through the new one (B4b). No `tsx` or other runner: it is not installed, and `npx` would download it. Every page at three sizes and two themes (A5's finish review, 110 shots) takes about two minutes; wait for a staff page by a heading of its content (Today: *Portions per dish*), not by a phrase that may change. Reading them: a full-page shot draws the sticky and fixed bars where the viewport ended, which is the shot, not the page; the pointer stays where it last clicked, so a shot also shows that control's hover, which is how A5 found the rail's unreadable current page.
- **CI:** the job *Frontend build, specs, end to end* in `.github/workflows/ci.yml` runs inside the Playwright image `mcr.microsoft.com/playwright:v1.64.1-resolute` (D39: Chromium and its system libraries are already in it, so nothing is installed from Ubuntu's mirrors; never add `npx playwright install --with-deps` back), then `npm ci`, `npm run build`, `npm test` and `npm run e2e` (`CI` is set, so nothing is reused and the API starts on a fresh database). On a failure it uploads `playwright-report` (HTML report and traces, kept 5 days, D34): download it from the run's page and open `index.html`, or `npx playwright show-trace <trace.zip>`.
- **What the UI does:** README §8.5; codes and routes: README §7; UI conventions: the `angular-frontend` skill.
- **Don't open:** `node_modules/`, `dist/`, `coverage/`, `test-results/`, `playwright-report/`, the backend.

## When to use

- A page, component, service, store or helper under `frontend/src` is added or changed: its specs change in the same PR.
- A user flow changes (ordering, cancelling, publishing): the end-to-end test of that flow changes in the same PR.
- An API change alters what the UI shows: update the fakes and the affected specs.

## Layout and naming

```text
frontend/
  src/app/**/<name>.ts                 production code
  src/app/**/<name>.spec.ts            its spec, next to it (the thin HTTP services share core/api/api-services.spec.ts)
  src/testing/api-fakes.ts             builders for API records, shared by specs
  e2e/<flow>.e2e.ts                    one file per flow: accounts, admin, change-order, counter, navigation, student-ordering, publisher
  e2e/support/api.ts                   API calls a test uses to arrange data (signInAsManager, the seeded staff)
  e2e/support/auth.ts                  signing in, registering and signing out through the pages
  e2e/global-teardown.ts               deletes the run's temporary database (path in E2E_DATABASE)
  playwright.config.ts, tsconfig.spec.json   (the spec runner is configured in angular.json, test target)
```

- `describe('<ClassOrFunctionName>', ...)`; each `it` reads **given … when … then …** in plain words, the frontend form of the backend's `Given_When_Then`: `it('given a closed day, when the page loads, then Add to cart is disabled', ...)`.
- Playwright: `test.describe('<flow>')`, `test('<what the user does> → <what they see>')`.

## Rules for every spec

1. **Arrange / Act / Assert**, separated by a blank line. One behaviour per `it`; no `if`, loops or `try` in a test body (a table of cases is a `for` over an array **outside** the `it`, one `it` per case).
2. **No server, no real clock.** `TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] })`, then `HttpTestingController.expectOne(...)` for every request the code sends and `.flush(body)` or `.flush(problem, { status, statusText })`; `afterEach(() => http.verify())`. "Today" and the cutoff always come from a flushed `/api/v1/canteen/settings` (`settings({ today: '2026-11-02', todayOrdersClosed: true })`), never from `new Date()`.
3. **Assert what the user sees or what the API receives:** rendered text, a button's `disabled`, the request's method, URL, params and body. Not private fields, not which method ran.
4. **Every request a component sends is asserted** (its URL and, for a write, its body), and every refusal the component handles has a spec that flushes the error and checks the message (`problemMessage`).
5. `localStorage.clear()` in `beforeEach` of any spec whose code reads `localStorage`; specs share no state and pass in any order.
6. **Vitest matchers, not Jasmine's:** `toBe(true)` / `toBe(false)`, never `toBeTrue()` / `toBeFalse()`; `vi.fn()` and `vi.spyOn()` if a spy is ever needed (none is today: fakes and `HttpTestingController` cover it).
7. **Zoneless:** nothing re-renders by itself in a spec. After setting an input, clicking or flushing a request, call `fixture.detectChanges()` (or `await fixture.whenStable()`) before reading the DOM. A spec cannot prove the real app re-renders on its own; the end-to-end tests do.
8. A page's own data loads are answered in the order the page sends them (a helper such as `answerLoad(settings, menus, products)`); a reload after an action is answered again, so `http.verify()` proves no request was left unanswered and none was sent twice.
9. A parent that only switches pages (`AppComponent`) is tested with its pages replaced by stubs (`TestBed.overrideComponent(..., { set: { imports: [...] } })`); each page has its own spec.
10. Components are created with `TestBed.createComponent`, inputs set with `fixture.componentRef.setInput(...)`, then `fixture.detectChanges()`; query the DOM through `fixture.nativeElement` with text or `aria-label`, not CSS classes. Angular drops the whitespace between elements, so `textContent` runs words together ("Ana PopTo collect"): compare a phrase across elements with `words(element)` (`src/testing/dom.ts`), which joins the text nodes with spaces, not with `textContent`. **But `words()` also hides a space the page lost:** where two elements must read with a space between them on screen ("10 left", "12:15 to 12:30"), assert that cell's `textContent` as well (UI4: the Week and My orders specs passed while the page showed "10left"; the e2e run found it). Text inside a closed `details` or a `hidden` element is still in `textContent`: show a state with one element, not two toggled ones.

## Rules for every end-to-end test

11. **Real everything:** the UI on `:4200`, the API on `:5080`, real HTTP and SQLite. Arrange through the API (`e2e/support/api.ts`) only what the flow under test does not create itself. **Sign in first (D42), through the pages (B3):** the test's `request` signs in as the manager through the API only to arrange data (`signInAsManager(request)`); the page signs in the way a person does: `registerNewStudent(page)` (a new student every test, so R11 never meets an earlier run's order) or `signInThroughPage(page, 'staff', staff.manager)`. Never sign the page in through `page.request`. The manager is the SYNTHETIC account of `appsettings.Development.json`: the e2e API runs in Development.
12. **Re-runnable on the same database, any number of times** (as the `postman-newman` skill): dish names carry a run id (`` `Soup ${runId}` ``); a menu date is a free day asked from the API (`freeMenuDates`), never a fixed date; each test gets a **new browser context** (no cookie) and registers a new student.
13. **Clock-independent:** read `/api/v1/canteen/settings` and assert against it (today closed or not); with the config's `00:00` cutoff, today is closed and tomorrow open.
14. Locate by role and text (`getByRole('button', { name: 'Place pre-order' })`, `getByText`); wait with Playwright's auto-waiting assertions (`await expect(locator).toBeVisible()`), never `waitForTimeout`. **After a click that sends a request, wait for what the answer shows before a `page.goto`:** a `goto` reloads the app and can cancel the request still running. The accounts test signed out and opened `/register` at once; when the sign-out was slow it was cancelled, the cookie stayed, `/register` sent the student to the menu, and the test failed about once in a hundred runs (F1). A helper that ends in a request waits for its result itself (`signOut` waits for a sign-in page).
15. One flow per test, with its own asserts on what the user sees at each step; a failure leaves a trace and a screenshot (`trace: 'retain-on-failure'`).

## Example: a component spec

```ts
describe('ProductCardComponent', () => {
  let fixture: ComponentFixture<ProductCardComponent>;

  beforeEach(() => {
    fixture = TestBed.createComponent(ProductCardComponent);
    fixture.componentRef.setInput('product', product({ name: 'Tomato soup' }));
  });

  it('given no portions left, when shown, then the button says Sold out and is disabled', () => {
    fixture.componentRef.setInput('portionsLeft', 0);

    fixture.detectChanges();

    const button: HTMLButtonElement = fixture.nativeElement.querySelector('button');
    expect(button.textContent).toContain('Sold out');
    expect(button.disabled).toBe(true);
  });
});
```

## Example: an end-to-end test

```ts
test('student orders on the next open day → confirmation, then the dish shows fewer portions', async ({ page, request }) => {
  const [date] = await freeMenuDates(request, 1);
  const soup = await createDish(request, `Tomato soup ${runId}`);
  await publishMenu(request, date, [soup.id], { portions: 2, capacity: 5 });

  await page.goto('/');
  await page.getByRole('button', { name: formatMenuDate(date) }).click();
  await page.locator('cc-product-card', { hasText: soup.name }).getByRole('button', { name: 'Add to cart' }).click();
  await page.getByRole('button', { name: /Place pre-order/ }).click();

  await expect(page.getByText('Lunch is on its way.')).toBeVisible();
});
```

## Done when

- [ ] `npm test` passes and every changed file under `src/app` has its spec changed with it. **Logic a change adds gets its own spec even when the old specs still pass:** a new `computed`, a new `@if` branch or a new value shown (a redesign that keeps the old behaviour and adds a block is the usual case: the meal ticket's chosen-window block went untested until the Sprint 4 re-review, `PROMPTS.md` entry 35).
- [ ] `npm run e2e` passes, and passes again right after on the same database (start the API with `Canteen__OrderCutoffLocal=00:00` and `npm start` yourself, run twice, then stop them).
- [ ] Every server you started is stopped: on Windows, stopping a background shell leaves `node` / `dotnet` children running, so check that nothing answers on `:4200` and `:5080` and kill what does. Check by process (`tasklist | grep -iE "CampusCanteen|node.exe"`) or with `curl`, never by grepping `netstat` for `LISTENING`: this machine's `netstat` does not print that word, so the check passed while a stale API still held `:5080`, and Playwright reused it (its database already deleted) and every test failed with a 500 (`PROMPTS.md`, entry 25).
- [ ] Every request a changed component sends, and every refusal it handles, is asserted in a spec. **Check it in the coverage, not by eye:** after `npm test`, open each changed file's row in `frontend/coverage/campus-canteen-web/app/<area>/index.html`; an uncovered line or branch in it is a request, refusal or change nobody tested, so add the spec or say in the PR why it stays (frontend coverage is reported, not gated, D33). The Sprint 5 review found two such gaps this way: the counter page's load failures and the menu editor's places (`REVIEW.md`, Sprint 5; `PROMPTS.md`, entry 61).
- [ ] No spec depends on the real clock, the network or another spec; no end-to-end test on a fixed date or name.
- [ ] README §11 (frontend tests) and §17 (how to run them) are true.
- [ ] If the change made anything in *Context* untrue (a helper, a version, a command), *Context* is updated in the same change.
- [ ] If the run went wrong somewhere (wrong output, a missing rule), the skill is fixed too and `PROMPTS.md` says what changed and why (D26).
