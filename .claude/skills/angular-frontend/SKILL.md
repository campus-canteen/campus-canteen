---
name: angular-frontend
description: Builds and changes the CampusCanteen web UI for phones and desktops in frontend/ (Angular 22 standalone components, signals, Tailwind 3) as a thin client of the /api/v1 routes, with no business rule of its own. Covers the folder layout, one typed HTTP service per API resource, models that mirror the API's records, the canteen clock taken from the API (never the browser), error codes turned into messages, the routes and role areas, page and component conventions, and keeping README §8.5 true. Use for any change under frontend/src (a page, a component, a service, a model) and whenever an API route, request, response or error code the UI uses changes.
---

# angular-frontend: a thin client of the API, phone first

The UI shows what the API says and sends what the user chooses. Every rule (cutoff, stock, slot capacity, one order per day) lives in the API (README §5); the UI may only *hint* at it (a disabled button, a "closed" label) from data the API returned, and always shows the API's answer when it refuses.

## Context (read this instead of exploring)

- **Stack:** Angular **22.2** (D32; build with `@angular/build`) standalone components (no NgModules; `@angular/router` with lazy pages, `app.routes.ts`, configured in `app.config.ts` with `withComponentInputBinding`, in-memory scrolling and `withViewTransitions` skipped under reduced motion; `index.html` needs `<base href="/">` or a two-level URL loads a blank page), signals for state, Angular's current defaults (D33): **zoneless** change detection (no `zone.js`), **OnPush** components (Angular 22's default, so no `changeDetection` is set) and the `fetch` HTTP backend (`provideHttpClient()` in `src/main.ts`), Tailwind **3.4** with the design tokens of D43 (README §8.5 *Design*): every colour is a CSS variable in `src/styles.css` with a light and a dark value, and `tailwind.config.js` **replaces** Tailwind's palette, radii and shadows with them (steel `canvas`, `surface`, `sunken`, `rim` / `rim-strong`, `fg` / `fg-muted`, `action` / `on-action`; food `soup`, `main`, `side`, `dessert`; state `danger`, `ok`, `closed`, `soldout`, each with `-soft`; radii `rounded-sm` 2 px, `rounded` 4 px, `rounded-lg` 8 px; the one shadow `shadow-lift`; `min-h-tap` / `h-tap` 44 px; `duration-quick` / `duration-base`, `ease-out`), `font-display` Archivo semi-condensed with tabular figures and `font-sans` Public Sans, both bundled from `@fontsource-variable`, TypeScript strict with `strictTemplates` (every template binding type-checked; nothing suppressed). Node.js 22.22.3+ or 24.15+. Phones from 360 px up (no `min-width` since A2): base classes for the phone, `sm:`/`md:`/`lg:`/`xl:` for wider screens.
- **Dev server:** `npm start` = `ng serve --proxy-config proxy.conf.json` on `http://localhost:4200`; `/api` is proxied to the API on `http://localhost:5080`, so services call relative URLs (`/api/v1/...`) and the API needs no CORS.
- **Layout (`src/app/`):**
  - `core/api/` one `<resource>-api.service.ts` per API resource: `menu-items` (`getProducts` the active dishes, `getAll` every dish, `create`, `update`, `delete`), `daily-menus`, `orders`, `reports`, `canteen` (settings, D31), `forecast` (`getForecast(days = 5)`, UC-10), `auth` (`signIn`, `signOut`, `getMe`), `accounts` (`register`; the administrator's `getStaff`, `createStaff`, `updateStaff`, R18); `api-error.ts` (`problemMessage(error, fallback)`: the message for an error `code`, else the API's `detail`, else the fallback; `problemCode(error)`: the code alone, to put a message under its field).
  - `core/models/api.models.ts`: every request and response shape, plus UI-only shapes (`MenuDish`, `CartItem`).
  - `core/state/`: `CartStore` (one menu day, capped at the portions left, with its pickup window: `pickupStart()`, `choosePickup`, `keepPickupIn(slots)` keeps a window with a free place or takes the first free one, `toOrder()` the `PlaceOrderRequest`); `CanteenClockStore` (A3, D31: `load()` asks `GET /canteen/settings` and every page that shows the clock calls it when it opens; `settings()`, `day()`, `secondsToCutoff()` and `countdown()`, today's countdown from the API's `nowLocal` plus the time elapsed since that answer, from the `ELAPSED_MS` token, `performance.now()`; at zero it asks the API again); `SessionStore` (who is signed in: `current()` asks `GET /api/v1/auth/me` once, a 401 means nobody; `signedIn(account)` after a sign-in; `ended()`; `signOut()`, which also empties the cart; memory only). **No student id in the UI (D42, B2):** the API takes the student from the HTTP-only sign-in cookie (`placeOrder` sends no `studentId`, `getMyOrders()` reads `/api/v1/me/orders`); every route but the canteen settings needs a signed-in account.
  - `core/auth/access.ts` (B3, ADR-042 *Sign-in pages*): `HOME`, `SIGN_IN_PAGE_OF` and `SIGN_IN_PATH` per role (three sign-in pages: `student`, `staff` for the manager and counter staff, `admin`), `roleOfUrl`, `landingFor(role, next)` (the `next` page only inside the role's own area), `areaGuard(role)` on each area's route, `signedOutGuard` on the sign-in and register pages, and `signInEndedInterceptor` (registered in `app.config.ts`: a 401 outside `/api/v1/auth/` ends the session and opens the area's sign-in with `next` and `reason=ended`).
  - `core/time/canteen-time.ts`: `CanteenDay` (the API's today and whether today is closed) and pure helpers `isClosed(date, day)`, `addDays`, `formatMenuDate`, `pickupWindows(settings)` (a new menu's default slots from the API's pickup settings, D3), `secondsOfDay`, `formatCountdown(seconds)` ("1 h 5 min", "12 min", "45 s"), `orderDeadline(date, day, countdown)` (the ticket's cutoff line: closed, the countdown for today, or a later day's cutoff).
  - **Routes (README §8.5 *Pages and areas*):** the student's area at `/` (`/week`, `/ticket`, `/orders`, `/orders/:id`, `/me`) in `StudentShellComponent`; `/manage/...`, `/counter`, `/admin` (the staff accounts page) in `StaffShellComponent` (area from the route's `data`); `/sign-in`, `/staff/sign-in`, `/admin/sign-in` (one `SignInPageComponent`, `page` in the route's data; `admin/sign-in` is declared before `admin` so it is not inside the guarded area) and `/register` outside the shells; unknown URLs go to `/`. Every area is guarded for its role. Pages not built yet are `PlaceholderPageComponent` with `heading`, `note`, `link`, `linkLabel` in the route's `data`.
  - `features/<area>/`: `auth` (`SignInPageComponent`, `RegisterPageComponent`, `AuthFrameComponent`; an account on another kind's sign-in page is signed out again and pointed to its own; the administrator's page also asks for the authenticator code, sent as `code`, and an administrator on another page, refused with `Account.CodeRequired`, is pointed to it, R17), `shell` (`StudentShellComponent`: top bar with today and the countdown to the cutoff (a `timer`, the long form from `xl`), top navigation from `md`, bottom bar of four below; `StaffShellComponent`: rail from `lg`, a *Menu* drawer below, closed by any rail link; `AccountCardComponent`, the account and *Sign out* in Me and the rail's foot; `ThemeSwitchComponent`; `BrandComponent`; `PlaceholderPageComponent`; `areas.ts`, every navigation's items), `menu` (`StudentMenuPageComponent`: the serving line, pans grouped by category, its own search, `?day=` as an input, the ticket as the side panel from `lg` and a ticket bar to `/ticket` below; `ProductCardComponent`; `serving-line.ts`: `DAYS_AHEAD`, `dishesOf(menu, products)`, `servingLine(dishes)`), `cart` (`CartPanelComponent`, the ticket: inputs `slots`, `dateLabel`, `deadline`, `closed`, `placing`, `titled`, output `checkout`; `TicketPageComponent` at `/ticket`, which loads the cart day's windows and places the order), `week` (`WeekPageComponent`: every published day with its state, dishes and a link to `/?day=`), `confirmation` (`OrderPageComponent` at `/orders/:id`: finds the order among `getMyOrders()`, the API has no route for one order), `orders` (`MyOrdersPageComponent`), `me` (`MePageComponent`), `admin` (`StaffAccountsPageComponent`: the add form, then a table from `xl` and a card per account below it, R18; `STAFF_ROLE_LABEL`; codes whose app-wide message speaks to someone signing in get a page message there), `manage` (A4, the manager's area: `TodayPageComponent` at `/manage`, today's report joined to the dishes, pans in one grid in serving-line order, `WindowLoadComponent` per window; `MenusPageComponent`, publishing only, the forecast as one hint line; `DishesPageComponent`, every dish with add, edit in the row, deactivate or reactivate, delete after a second click, `dishFieldOf`; `ForecastPageComponent` with `ForecastChartComponent`, bars in HTML so labels keep their size, a table of the same values; `ReportsPageComponent` with `DayReportComponent`; the forecast is display only, never filling in a form, R10; a day without a menu, `DailyMenu.NotFound`, is an empty state, not an error); `shared/`: `icon.component.ts`; `shared/ui/`, the D43 base components: `button[ccButton]` (`variant` primary, secondary, quiet, danger; `size` md, lg), `cc-field` with `input[ccInput]` (label, hint or error, `aria-describedby` and `aria-invalid` wired), `button[ccChip]` (`pressed`, optional food `tone`), `cc-pan` (a dish: name, price, a `meter` of `left` out of `total`, the action projected; `panState()`: full, low at 20 % or less, sold out) and `button[ccWindowSlot]` (a pickup window: start to end, one mark per place up to 24, "N left" or "Full", disabled when full); `food.ts` (`foodTone(category)` by name, `FOOD_FILL`). `core/state/theme.store.ts`: `ThemeStore` (`system`, `light`, `dark`; sets `data-theme` on `<html>`, stored under `cc.theme`), switched in Me and at the foot of the staff rail. `CartStore` keeps its menu day (`date()`, `forDate(date)`: another day empties it), so the cart survives navigation.
- **What the UI does and which slices it calls:** README §8.5. Routes and response records: README §7 and `src/CampusCanteen.Api/Features/**/<Slice>Response.cs`. Error codes: README §7.
- **Tests:** the `frontend-testing` skill (unit and component specs next to the code, Playwright end-to-end tests in `frontend/e2e/`).
- **Don't open:** `node_modules/`, `dist/`, `.angular/`, `src/CampusCanteen.*` beyond the response records you mirror.

## When to use

- Adding or changing a page, component, service, model or helper under `frontend/src`.
- An API route, request, response or error code that the UI uses changes (same PR as the backend change).

Not for tests (use `frontend-testing`) or backend slices (use `cqrs`).

## Rules

**The API decides**
1. No business rule in the UI. A hint (disabled *Add to cart*, *closed* label, *full* slot) is computed only from data the API returned: portions left, slot capacity and bookings, `GET /api/v1/canteen/settings`. When the API refuses, show `problemMessage(error, '<fallback>')`; never guess why.
2. **The clock comes from the API (D31).** The canteen's today, cutoff, "is today closed" and the time now come from `GET /api/v1/canteen/settings` through `CanteenClockStore.load()` (a page calls it when it opens; the shell's countdown reads the same store); the countdown adds only elapsed time (`ELAPSED_MS`), never the wall clock; dates are `yyyy-MM-dd` strings handled by the helpers in `core/time/canteen-time.ts`. Never `new Date()` or `toISOString()` for a canteen date (it is the browser's zone or UTC), and never a hardcoded `10:00`: the cutoff is configurable (`Canteen:OrderCutoffLocal`). The same goes for the pickup hours, window length and capacity (D3): they come from the settings response (`pickupWindows`), never from constants; anything that needs them stays disabled until it loads.
3. A new error code the UI can meet gets a message in `api-error.ts` in the same change; the message says what the user can do next and never names a value the API configures (`Order.OrdersClosed` and `Order.CancelWindowClosed` said "10:00" until A3, though the cutoff is `Canteen:OrderCutoffLocal`). Exception: a code whose API `detail` already says what to do and carries a limit the API sets (`Account.PasswordTooShort`: "Password must have at least 8 characters.") keeps the detail, so the UI never hardcodes the limit; say so in a comment there. A form puts a field's error under that field (`problemCode` to choose it) and anything else in the banner.

**Services and models**
4. One service per API resource in `core/api/`, `@Injectable({ providedIn: 'root' })`, `inject(HttpClient)`, one method per slice, returning `Observable<Response>`; relative `/api/v1/...` URLs; query values through `params`. No component calls `HttpClient` directly.
5. Models mirror the API's records field for field in camelCase (`DateOnly` → `IsoDate`, `TimeOnly` → `IsoTime` `"12:00:00"`, `Guid` → `Guid`). A response record that changes in the backend changes here in the same PR.
6. The API does not promise an order for a menu's children, except pickup slots, which it returns by start time; a list the UI shows in a specific order is sorted in the UI.

**State, pages and components**
7. Standalone components (the default: no `standalone` flag), selector `cc-<name>`, file `<name>.component.ts`, inline `template`, no `changeDetection` (OnPush is the default, D33); `input()`, `input.required()`, `output()`, `computed()` and `signal()`, no `@Input`/`@Output` decorators, no `ngOnChanges`.
8. A **page** (`*-page.component.ts`) is a lazy route in `app.routes.ts` and loads everything it shows in its constructor, so opening it again always shows fresh data; a route param or `data` value arrives as an `input()` (`withComponentInputBinding`), and a page that stays while its param changes reloads in an `effect`. Moving to another page is a link (`<a routerLink>`, `a[ccButton]` when it looks like a button), never a button with a click handler; after an action, `router.navigate`. Every navigation marks the current place (`routerLinkActive` with `ariaCurrentWhenActive="page"`), every route has a `title` (`<Page> | CampusCanteen`), and a new route gets a row in README §8.5 *Pages and areas* and in `app.routes.spec.ts`. A component below a page gets data through inputs and reports through outputs.
9. **Everything a template reads is a signal** (or an input or `computed`), because the app is zoneless and OnPush: a plain field changed in a subscribe callback is never re-rendered. Form values are writable signals bound with `[(ngModel)]="name"`; a collection in a signal is replaced, never mutated (`selected.update(ids => new Set(ids).add(id))`).
10. Root-level state only in `core/state/`: the cart (`CartStore`). `localStorage` only from a store there, wrapped in `try`/`catch`. Who is signed in is the API's to say (`GET /api/v1/auth/me`), never a value the UI keeps or sends.
11. One banner at a time per page: a success clears the last error and an error clears the last success (a private `notify(message, error = '')`).
12. Every button that sends a request is disabled while it runs (a `saving`/`placing`/`loading` signal) and when its input is incomplete.
13. **Styling keeps to the design (D43, README §8.5):** Tailwind utilities with the tokens only (the config has no other colours, so `bg-white` or `text-red-700` does not exist); never a hex value in a template, SVG included (`fill-action`, `currentColor`). Use the base components in `shared/ui/` before writing a button, input, chip, dish or pickup window by hand. Hairline `border border-rim` for separation and `border-rim-strong` for controls; `rounded` for pans, chips and controls, `rounded-lg` for panels, nothing rounder except `rounded-full` for a dot; `shadow-lift` only on what floats (the ticket, an open menu), never a hard offset shadow. **Food colours mean food only** (a pan's fill, a category mark, through `FOOD_FILL`) and **state colours state only** (`danger` errors, `ok` success, `closed` a closed day, `soldout` a sold-out dish; text in the colour on its `-soft` ground); the primary action and every chosen chip, slot or option is `bg-action text-on-action`. `font-display` for headings and **every number** (prices, counts, times, and a number typed into a field: the authenticator code fell back to the browser's monospace until it got `font-display`); text at least `text-sm`, never `text-xs` or a pixel size. Every state reads without colour too (a word, a mark, hatching). A data table is a semantic `<table>` only from the width where its columns fit without breaking a word; below it each row is a card with its labels (the staff accounts: `xl`; at 768 px the table broke emails mid-word). Touch targets at least `min-h-tap`. A new colour goes into both themes in `styles.css` and its pair into `src/styles.contrast.spec.ts`. Sentence case, so no `uppercase` labels, no `→` on buttons and no `·` meta strings. Global CSS lives only in `src/styles.css` (tokens, fonts, the focus ring, `.perforation`, `.hatch`, reduced motion); no new CSS files; an inline style only for a value bound from data (a fill bar's `[style.width.%]`). Every interactive element keeps the global `:focus-visible` ring; a chosen chip or window sets `aria-pressed`, decorative SVG `aria-hidden`.

**Change hygiene**
14. A new npm dependency only with a reason in the PR; versions are pinned by `package-lock.json` (`npm install <pkg>@<exact>` then commit the lock). Prefer a release that has been out a couple of weeks over one a few days old. `npm audit` stays at 0 and `npm ci` prints no deprecation warning.
15. An Angular upgrade goes one major version at a time with `ng update @angular/core@<n> @angular/cli@<n>`, and after each step `npm run build`, `npm test` and `npm run e2e` pass before the next. Read every migration's diff: migrations keep the old behaviour (they may pin settings), can leave a config that does not build (Angular 22's `strictTemplates: false` with extended diagnostics, NG4003), and schematics may reformat whole files (the Jasmine → Vitest refactor re-indented to 4 spaces): keep only the real change.
16. README §8.5 (what each workspace does, which slices it calls, what is not in the UI) and §8.2 (layout) stay true in the same PR.

## Example: a service and a page that use the API's clock

```ts
// core/api/canteen-api.service.ts
@Injectable({ providedIn: 'root' })
export class CanteenApiService {
  private readonly http = inject(HttpClient);

  getSettings(): Observable<CanteenSettings> {
    return this.http.get<CanteenSettings>('/api/v1/canteen/settings');
  }
}
```

```ts
// a page: loads its data when shown, hints from API data only, shows the API's refusal
@Component({ selector: 'cc-example-page', imports: [ButtonComponent], template: `
  @if (error()) { <div class="rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</div> }
  <button ccButton (click)="order()" [disabled]="placing() || closed()">Order</button>
` })
export class ExamplePageComponent {
  private readonly canteen = inject(CanteenApiService);
  readonly day = signal<CanteenDay | null>(null);
  readonly placing = signal(false);
  readonly error = signal('');
  readonly closed = computed(() => !this.day() || isClosed('2026-11-11', this.day()!));

  constructor() {
    this.canteen.getSettings().subscribe({
      next: settings => this.day.set({ today: settings.today, todayClosed: settings.todayOrdersClosed }),
      error: (error: unknown) => this.error.set(problemMessage(error, 'The canteen settings could not be loaded.'))
    });
  }
}
```

## Done when

- [ ] `npm run build` (in `frontend/`) finishes with no error or warning from our code.
- [ ] No `new Date()`/`toISOString()` for a canteen date and no hardcoded cutoff in `src/app`. The one exception is calendar arithmetic on a date the API gave (`addDays`, `formatMenuDate` in `canteen-time.ts`, done in UTC so the browser's zone never shifts the day); nothing reads "now" from the browser.
- [ ] Every request has a typed service method and a model mirroring the API record; every refusal is shown through `problemMessage`.
- [ ] Specs and end-to-end tests updated with the `frontend-testing` skill, and `npm test` and `npm run e2e` pass.
- [ ] README §8.5 / §8.2 updated when what the UI does, calls or contains changed.
- [ ] If the change made anything in *Context* untrue, *Context* is updated in the same change.
- [ ] If the run went wrong somewhere (wrong output, a missing rule), the skill is fixed too and `PROMPTS.md` says what changed and why (D26).
