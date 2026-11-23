---
name: angular-frontend
description: Builds and changes the CampusCanteen desktop web UI in frontend/ (Angular 22 standalone components, signals, Tailwind 3) as a thin client of the /api/v1 routes, with no business rule of its own. Covers the folder layout, one typed HTTP service per API resource, models that mirror the API's records, the canteen clock taken from the API (never the browser), error codes turned into messages, the per-browser student id, page and component conventions, and keeping README §8.5 true. Use for any change under frontend/src (a page, a component, a service, a model) and whenever an API route, request, response or error code the UI uses changes.
---

# angular-frontend: a thin desktop client of the API

The UI shows what the API says and sends what the user chooses. Every rule (cutoff, stock, slot capacity, one order per day) lives in the API (README §5); the UI may only *hint* at it (a disabled button, a "closed" label) from data the API returned, and always shows the API's answer when it refuses.

## Context (read this instead of exploring)

- **Stack:** Angular **22.2** (D32; build with `@angular/build`) standalone components (no NgModules, no router: `AppComponent` switches pages with signals), signals for state, Angular's current defaults (D33): **zoneless** change detection (no `zone.js`), **OnPush** components (Angular 22's default, so no `changeDetection` is set) and the `fetch` HTTP backend (`provideHttpClient()` in `src/main.ts`), Tailwind **3.4** with the design tokens of D41 in `tailwind.config.js` (`tile`, `ink`, `muted`, `tray` / `tray-dark` / `tray-soft`, `mint`, `mustard`, `tomato` / `tomato-ink`, `lilac`, each with a `-soft` tint; `font-display` Bricolage Grotesque, `font-sans` Instrument Sans, both bundled from `@fontsource-variable`; the one shadow `shadow-flat`), README §8.5 *Design*, TypeScript strict with `strictTemplates` (every template binding type-checked; nothing suppressed). Node.js 22.22.3+ or 24.15+. Desktop only: `body { min-width: 1080px }` (D30).
- **Dev server:** `npm start` = `ng serve --proxy-config proxy.conf.json` on `http://localhost:4200`; `/api` is proxied to the API on `http://localhost:5080`, so services call relative URLs (`/api/v1/...`) and the API needs no CORS.
- **Layout (`src/app/`):**
  - `core/api/` one `<resource>-api.service.ts` per API resource: `menu-items`, `daily-menus`, `orders`, `reports`, `canteen` (settings, D31), `forecast` (`getForecast(days = 5)`, UC-10); `api-error.ts` (`problemMessage(error, fallback)`: the message for an error `code`, else the API's `detail`, else the fallback).
  - `core/models/api.models.ts`: every request and response shape, plus UI-only shapes (`MenuDish`, `CartItem`).
  - `core/state/`: `CartStore` (one menu day, capped at the portions left). **No student id in the UI (D42, B2):** the API takes the student from the sign-in cookie (`placeOrder` sends no `studentId`, `getMyOrders()` reads `/api/v1/me/orders`); every route but the canteen settings needs a signed-in account, and the sign-in pages come in B3.
  - `core/time/canteen-time.ts`: `CanteenDay` (the API's today and whether today is closed) and pure helpers `isClosed(date, day)`, `addDays`, `formatMenuDate`, `pickupWindows(settings)` (a new menu's default slots from the API's pickup settings, D3).
  - `features/<area>/`: `header`, `menu` (`StudentMenuPageComponent`, `ProductCardComponent`), `cart`, `confirmation`, `orders` (`MyOrdersPageComponent`), `publisher` (`PublisherPageComponent`, which loads the forecast, and `DemandForecastComponent`, which only shows it: display only, never filling in a form, R10); `shared/`: `icon.component.ts`, `dish-art.component.ts` (`cc-dish-art`: a flat picture per dish, motif from the category, colours from the id) and `hero-art.component.ts` (`cc-hero-art`: the one illustration, beside the student's day picker only).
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
2. **The clock comes from the API (D31).** The canteen's today, cutoff and "is today closed" come from `CanteenApiService.getSettings()`; dates are `yyyy-MM-dd` strings handled by the helpers in `core/time/canteen-time.ts`. Never `new Date()` or `toISOString()` for a canteen date (it is the browser's zone or UTC), and never a hardcoded `10:00`: the cutoff is configurable (`Canteen:OrderCutoffLocal`). The same goes for the pickup hours, window length and capacity (D3): they come from the settings response (`pickupWindows`), never from constants; anything that needs them stays disabled until it loads.
3. A new error code the UI can meet gets a message in `api-error.ts` in the same change; the message says what the user can do next.

**Services and models**
4. One service per API resource in `core/api/`, `@Injectable({ providedIn: 'root' })`, `inject(HttpClient)`, one method per slice, returning `Observable<Response>`; relative `/api/v1/...` URLs; query values through `params`. No component calls `HttpClient` directly.
5. Models mirror the API's records field for field in camelCase (`DateOnly` → `IsoDate`, `TimeOnly` → `IsoTime` `"12:00:00"`, `Guid` → `Guid`). A response record that changes in the backend changes here in the same PR.
6. The API does not promise an order for a menu's children, except pickup slots, which it returns by start time; a list the UI shows in a specific order is sorted in the UI.

**State, pages and components**
7. Standalone components (the default: no `standalone` flag), selector `cc-<name>`, file `<name>.component.ts`, inline `template`, no `changeDetection` (OnPush is the default, D33); `input()`, `input.required()`, `output()`, `computed()` and `signal()`, no `@Input`/`@Output` decorators, no `ngOnChanges`.
8. A **page** (`*-page.component.ts`) loads everything it shows in its constructor, so showing it again always shows fresh data; `AppComponent` only decides which page is shown. A component below a page gets data through inputs and reports through outputs.
9. **Everything a template reads is a signal** (or an input or `computed`), because the app is zoneless and OnPush: a plain field changed in a subscribe callback is never re-rendered. Form values are writable signals bound with `[(ngModel)]="name"`; a collection in a signal is replaced, never mutated (`selected.update(ids => new Set(ids).add(id))`).
10. Root-level state only in `core/state/`: the cart (`CartStore`). `localStorage` only from a store there, wrapped in `try`/`catch`. Who is signed in is the API's to say (`GET /api/v1/auth/me`), never a value the UI keeps or sends.
11. One banner at a time per page: a success clears the last error and an error clears the last success (a private `notify(message, error = '')`).
12. Every button that sends a request is disabled while it runs (a `saving`/`placing`/`loading` signal) and when its input is incomplete.
13. **Styling keeps to the design (D41, README §8.5):** Tailwind utilities with the design tokens only, never raw colours outside the SVG art; ink outlines (`border-2 border-ink`) instead of soft shadows (`shadow-flat` only on the meal ticket and open menus); radii by role (chips `rounded-full`, cards `rounded-2xl`, the ticket `rounded-3xl`); `font-display` for headings and big numbers; sentence case, so no `uppercase` labels, no `→` on buttons and no `·` meta strings; `tomato` only for states (sold out, closed, errors), with `tomato-ink` for its text. Global CSS lives only in `src/styles.css` (fonts, the focus ring, `.perforation`, reduced motion); no new CSS files, no inline `style` (an SVG's size comes from its attributes). Every interactive element keeps the global `:focus-visible` ring; a chosen chip or window sets `aria-pressed`, decorative SVG `aria-hidden`.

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
@Component({ selector: 'cc-example-page', template: `
  @if (error()) { <div class="rounded-2xl border border-red-100 bg-red-50 p-5 text-sm font-semibold text-red-700">{{ error() }}</div> }
  <button (click)="order()" [disabled]="placing() || closed()" class="rounded-xl bg-brand px-5 py-3 text-sm font-bold text-white disabled:opacity-50">Order</button>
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
