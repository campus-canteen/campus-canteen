# ADR-051: Tables for records, charts for statistics, motion with meaning, CSV exports

- **Status:** Accepted
- **Date:** 2026-11-30 (Sprint 6, item 9)
- **README:** §15 D51 · §12 Sprint 6 (item 9) · §8.5 · `DESIGN.md` (*Data*, *Do's and Don'ts*)
- **Amends:** [ADR-043](043-the-ui-design-the-serving-line.md) (the serving line stays; this adds how records, numbers and motion look)
- **Amended by:** [ADR-054](054-the-viewer-picks-each-charts-form.md) (each chart's form here becomes its default; the viewer picks among the forms that fit, pies included)

## Context

On 30 Nov 2026 the teacher gave feedback on the UI built in Sprint 5 (D43):

- it uses **too many cards**: My orders, Week, Published menus, the Counter, Forecast's per-dish view and, below 1024 px, Dishes, Reports and the staff accounts are a card per record;
- lists of records would read better as **tables**;
- statistics (Today, Reports, Forecast) should be **charts**; today they are numbers, pans and a few bars drawn in HTML;
- the UI has **no WOW factor**: it is correct and calm, and nothing makes a person stop.

M1 added on the same day that staff and the administrator should be able to **export data** where it makes sense. The teacher's forecast log (D37) has so far been exported from the database by hand.

M1 chose a charting **library** over charts drawn by hand, and the default WOW factor below. Choosing a library: Apache ECharts 6.1.0 (Apache-2.0, released 19 May 2026, SVG or canvas, tree-shakable, an `aria` module) against Chart.js 4.6.2 (released a week before, canvas only, so its text is neither selectable nor crisp at every zoom). Hand-drawn SVG was the third option: no dependency, but every axis, tooltip and resize written and tested by us.

## Decision

Chosen by M1 on 30 Nov 2026. D43's character (*the serving line*: steel, food colours that mean food, the pan) stays; this decides how records, numbers and motion look inside it.

### Where cards go and where they stay

Cards stay only where a thing is a thing a person picks or holds; records and numbers become tables and charts.

| Page | Before | After |
| --- | --- | --- |
| Student menu | a pan per dish | **stays**: the pan is the design's signature and a dish to pick, not a record |
| Ticket, order page | one panel | **stays**: the ticket is one object |
| My orders | a card per order | a table (day, window, dishes, status, actions) from `md`; compact rows below |
| Week | a card per day | a days × dishes table (portions left in each cell, the day's state in its header), with the order link per day |
| Today (manager) | totals, a pan grid, window bars | a dashboard: KPI tiles, portions per dish as one horizontal bar chart (sold out marked in words too), windows as a column chart of booked against capacity, the status split as a stacked bar |
| Reports | totals, a table from `lg`, cards below | KPI tiles, a table at every width, a stacked bar per dish (picked up, no-show, to collect, left), a column chart of the windows; the period view adds a line chart of the days |
| Forecast | HTML bars, a table, a card per day per dish | an SVG column chart with the range as whiskers, the per-dish view as one days × dishes table; the accuracy view (item 3) adds a line chart |
| Published menus | a card per menu with its editor | a table of menus; *Edit* opens the editor in an expanded row |
| Dishes | a table from `lg`, cards below | a table at every width; the row editor stays inline |
| Counter | a card per order in each window | a table of orders per window, the window's progress as a bar in its header |
| Staff accounts | a table from `xl`, cards below | a table from `md`; compact rows below |

### Tables

One pattern in `shared/ui/` (a directive or classes, not a heavy component): a semantic `<table>` with a caption or a heading that names it, a sticky header, numbers right-aligned in the display face, hairlines between rows (no zebra stripes), sortable headers only where a person sorts (Dishes, Reports), a toolbar slot above for the filter and *Export CSV*. Below `md` a wide table scrolls sideways inside its own frame with the first column sticky, instead of turning into cards; a short table (My orders, Staff accounts) uses compact two-line rows.

### Charts

- **Apache ECharts 6.1.0**, pinned in `package-lock.json`, a dependency with its reason in the PR that adds it. **SVG renderer**, imported **tree-shaken** from `echarts/core` (only the bar, line and custom series and the grid, tooltip, legend and aria components we use); the PR that adds it records the bundle size before and after.
- **One wrapper of ours, `cc-chart`** (`shared/ui/charts/`), and no `ngx-echarts`: it creates the chart after the first render, takes its options from a signal input, resizes with a `ResizeObserver`, disposes on destroy and works zoneless. Typed **option builders** beside it (`barChart`, `columnChart` with the range as whiskers, `stackedBar`, `lineChart` with a band, `sparkline`) and a `cc-kpi` tile of our own (a number, a delta, a sparkline). They are the only code that knows ECharts, so a different library would change only them.
- **Themed from the D43 tokens:** one ECharts theme built at runtime from the CSS variables in `styles.css`, rebuilt when the theme switches; no colour is written in a component. Series use the steel and action tokens; a food colour only where the series is a food category; a state colour only for a state (picked up `ok`, no-show `danger`, sold out `soldout`). New tokens (the chart grid, series 2 and 3) get both themes and their pairs in the contrast spec.
- **Accessible:** ECharts' `aria` description is on, and every chart also gives its numbers as text (a table beside it or a summary sentence), so a screen reader, a person who cannot tell the colours apart and the end-to-end tests all read the same numbers. Specs test the option builders as pure functions; end-to-end tests check the text, not the drawing.

### Motion with meaning (the WOW factor)

Kept to the serving line, never decoration for its own sake:

- pans fill and empty with an eased height change when portions change; numbers count up when a dashboard opens; charts grow in on first view; the ticket "prints" (slides out of the counter) when an order is placed or changed; the cutoff countdown becomes a ring that drains toward the cutoff;
- a **live feel**: Today and the Counter refresh themselves while open (never during an action), and a number that changed pulses once;
- **one hero moment for students**: the top of the menu becomes a band with today's state, the countdown ring and how many portions are left canteen-wide.

The motion tokens grow from `quick` (120 ms) and `base` (200 ms) to a set with a slower **reveal** (about 400 ms) and a **count** duration, on the same ease-out curve. **Reduced motion turns every one of them off**, ECharts' own animation included.

### CSV exports

Where a person takes the data somewhere else, for staff and the administrator, **never on a student's page**:

- **Format:** UTF-8 with a byte-order mark (so Excel reads ș, ț, ă), comma-separated, RFC 4180 quoting, a header row in words, dates `yyyy-MM-dd`; file names `campuscanteen-<what>-<date or range>.csv`.
- **Built in the browser from what the page already loaded:** one helper, `downloadCsv(fileName, columns, rows)` in `core/`, and one *Export CSV* button in a table's toolbar. No new API route for them.
- **Where:** Reports (the day's dishes and windows; the period view too), Forecast (the days, and days × dishes), Dishes, Published menus (a row per menu and dish), Counter (the day's orders per window, a paper fallback; it holds student names and says so beside the button), Staff accounts (administrator). Not on Today: Reports has the same day.
- **The forecast log** (§10.8), which no page loads, gets a route for the administrator only (R16) that answers `text/csv`, and a *Forecast log* download on the administrator's page. This replaces the hand export of D37; the table and what it logs do not change.

## Consequences

- `DESIGN.md` gets a *Data* section (when a table, when a chart, the chart's anatomy and colours) and the new motion tokens; README §8.5 describes each page as it is rebuilt, and lists every export.
- The frontend gets its first charting dependency. It is pinned, `npm audit` must stay at 0, and if it ever blocks an Angular upgrade, only the option builders change.
- End-to-end locators move from cards to table rows; each step updates the flows it touches and runs them twice on one database.
- The Counter's CSV carries personal data (student names) out of the app; it is staff-only, labelled beside its button, and §8.5 names it.
- The work runs before Sprint 6's unstarted items (copy a menu, the forecast's accuracy, reports over a period, allergens, the counter's refresh), so those land on the new tables and charts instead of being redone; what does not fit by 3 Dec moves to Sprint 7 whole. The forecast's accuracy decision takes the next number, D52.
