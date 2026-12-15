*[CampusCanteen](../../README.md) · [README §12, Sprint plan](../readme/12-sprints.md) · Sprint 5*

# Sprint 5: A new UI for every role, accounts, a sharper forecast, and the data behind it

*Re-planned after the frontend usability fixes and the redesign were done in Sprint 4 (D41); mobile support and more backend and AI work take their place. Two weeks long, 12 to 26 Nov 2026, because an exam week falls inside it; every later sprint starts one week later. Re-planned again on 23 Nov: M1 put a full UI overhaul first (it takes in mobile support) and brought accounts into scope (D42), keeping every other item. Items 9–11 were added on 25 Nov, once items 1–7 were done; every item was done by the sprint's end.*

**Goal:** a UI that reads as a canteen at a glance, works on phones and has room for every role (D43); everyone signs in with a role (D42); the forecast earns its place (SSA tuned against the baseline) and grows towards the brief's "per dish"; the backend gets real schema migrations and records the demand a sold-out dish turns away; the hard rule is shown live in Postman.

**Scope:**

1. **The UI overhaul** (D43, *the serving line*; replaces D41 and D30's desktop-only limit, and takes in the earlier mobile item): researched and directed with the `impeccable` and `ux-designer` skills (`PRODUCT.md`, the direction contract in `.impeccable/surfaces/app.md`); new tokens, type and light and dark themes; a page map for the four roles with sign-in and register pages, built as routed pages; students phone first from 360 px with a bottom bar and the ticket in thumb reach, the manager desktop first, usable on a tablet; motion through View Transitions; `DESIGN.md` written from the built design; the `angular-frontend` and `frontend-testing` skills updated, and the end-to-end flows run on a phone viewport too.
2. **Accounts and roles** (D42, supersedes D10): students register, the other roles are seeded; sign-in pages by role, the administrator with extra sign-in data; roles enforced on every route; the signed-in student replaces the `studentId`. Its schema change is a migration M1 creates, so it follows item 5.
3. **SSA tuned with the Evaluate tool** (AI): rank and window become settings the tool can vary; each variant is a run in §10.6, also on a second seed with a regime change; `Ai:Provider` becomes `MlNet` only if SSA wins, either way with an ADR.
4. **Per-dish forecast** (AI, the D5 stretch goal): a design decided first (a dish's own series has gaps on the days it is not served, so a share of the day's total is the likely route), then the API's answer per dish, display only (R10).
5. **Schema migrations** (backend, D23): EF Core migrations replace `EnsureCreated`, so a schema change no longer means deleting `canteen.db`; M1 creates them personally (the project rules deny `dotnet ef` to Claude).
6. **Demand a sold-out dish turned away** (backend, the censored-demand pitfall of §10.7): `PlaceOrder`'s `DailyMenu.SoldOut` refusals counted per dish and day, shown in the day report, and available to the forecast's evaluation.
7. **The hard-rule Postman demo** (§9.3, step 3).
8. **Sprint-end `code-review` entry.**
9. **The counter staff's screens** (added 25 Nov 2026, from the backlog, once items 1–7 were done): a query of the day's orders for counter staff (`GetDayOrders`), then the `/counter` page that finds an order by window or name and marks it picked up or a no-show through the existing `MarkPickedUp` and `MarkNoShow`.
10. **The end-to-end flake** (added 25 Nov 2026): a phone accounts test failed once in a full run during item 6; find the cause and fix it, or record what was tried.
11. **Published menus edited and deleted in the UI** (added 25 Nov 2026, once items 9 and 10 were done): the last slices the UI did not reach (§8.5 *Not in the UI yet*), `UpdateDailyMenu` and `DeleteDailyMenu`, on the manager's Menus page: delete a menu, then edit one (portions, window capacities, dishes and windows added or removed). The API and its rules exist (R14, with tests and Postman requests); this is UI work only, and every R14 refusal shows the API's message.

Items 1 and 2 were built step by step, one PR each, from a step plan (steps A1–A5 and B0–B4b; item 5 is step B0); items 9 and 10 from another (steps C1, C2 and F1), and item 11 from a third (steps E1 and E2), before item 8. The plans are local working notes since D48; the deliverables below, with their PRs, are the progress record. Every other item ships as its own PR; whatever is unfinished on 26 Nov moves to Sprint 6 whole (risk 7).

**Who:** planned as in §2: the overhaul M3, with M1; accounts M1; SSA tuning and the per-dish forecast M5; the migrations M1; the sold-out counts M4 (reporting), with M3 (ordering); the Postman demo M4, with M3; the review M5. **As done:** M5 did items 3 (the SSA tuning sweep) and 7 (the live hard-rule demo); M1 integrated them (D46, and the rank re-run after ML.NET was found ignoring it) and built the rest with Claude: items 1, 2, 4, 5, 6 and 9–11, and the review (item 8), each PR reviewed before merging. §2's ownership table is unchanged.

**Deliverables**

- [x] Two design skills installed, `impeccable` and `ux-designer` (#69); `PRODUCT.md`, the direction, D42, D43 and the step plan (this re-plan)
- [x] The UI overhaul in the D43 design: light and dark, every role's page map, students on phones (360 px and up), the manager on tablets; `DESIGN.md`; specs and end-to-end tests on a phone viewport too (A1 #74, A2 #75, A3 #79, A4 #80, A5 the finish review and `DESIGN.md`)
- [x] Accounts and roles (D42): register, sign-in by role, roles on every route, with tests, Postman requests and the ADR completed (B1 #72, B2 #73, B3 #76, B4a #77, B4b #78)
- [x] SSA's rank and window tunable (and the series length, which has no effect, D36); 40 variants in §10.6 on two SYNTHETIC seeds, one with a regime change; `Ai:Provider = Baseline` kept by the result, D44 / ADR-044 (M5; the rank re-run by M1 after ML.NET was found ignoring it)
- [x] A per-dish forecast, its design recorded as a decision, display only (R10), with tests: D45, a share of the day's total by dish weights, in the API (#84) and on the Forecast and Menus pages
- [x] EF Core migrations instead of `EnsureCreated` (D23 updated)
- [x] Sold-out refusals counted per dish and day, in the day report, with tests and Postman requests (D47, R19: the API, the weights and Evaluate #89; shown on Reports and Today)
- [x] The hard-rule Postman demo: separate Newman cookie jars, overlapping last-portion requests, one 201 and one allowed 409, verified at zero stock
- [x] The counter staff's screens: `GetDayOrders` (C1 #92: UC-19, the API with tests and Postman requests) and the `/counter` page (C2: today's orders by window, search, *Mark picked up* and *Mark no-show*, with specs and an end-to-end test of its sign-in and empty states)
- [x] The end-to-end flake found and fixed, or what was tried recorded (F1: the accounts test opened `/register` before the sign-out had answered, so a slow sign-out was cancelled; `signOut` now waits for the sign-in page)
- [x] Published menus deleted (E1) and edited (E2) on the Menus page, with specs and an end-to-end flow; §8.5 no longer lists them as missing (E1 #96: *Published menus* listed and deleted with a second click; E2: each menu edited in its card)
- [x] Sprint-end `code-review` entry in `REVIEW.md`: 0 Critical, 0 Major, 2 Minor (two specs missing in the frontend), fixed with the two skill gaps it named (#98)
- [x] 776 tests, coverage 100 % (1466/1466, 510/510), Newman 222/560 twice, 528 specs, 29/29 end to end
