# ADR-054: The viewer picks each chart's form; pies for the parts of a whole

- **Status:** Accepted
- **Date:** 2026-12-02 (Sprint 6, item 12)
- **README:** §15 D54 · §12 Sprint 6 (item 12) · §8.5 · `DESIGN.md` (*Data*)
- **Amends:** [ADR-051](051-tables-charts-and-motion.md) (each chart's form there becomes its default form)

## Context

D51 gave every statistic one chart in one fixed form: a horizontal bar for named things, a column for time slots and days, a stacked bar for a split, a line for a trend. There are eight such charts, all on the manager's pages: on Today, the split of every portion cooked, the portions per dish and the bookings per pickup window; on Reports, the day's portions per dish and its windows, and a period's days; on Forecast, the days ahead and how accurate the forecast has been. The KPI tiles' sparklines are not charts a person reads closely.

On 2 Dec 2026 M1 asked for pie charts, and any other chart type that fits, as options the viewer chooses: "different options to view the data as the user wants. No need to show the same data in different forms. Let the user pick the chart type." M1 also decided that a choice is remembered per browser.

## Decision

Chosen by M1 on 2 Dec 2026:

- **One chart, its form chosen by the viewer.** Each chart stays one chart. A small control in its header, *Show as*, switches it among the forms that fit its data. The same numbers are never drawn twice on a page. The first form offered is the chart's D51 form, and it is the default.
- **Only forms that fit the data are offered:**

  | Chart | Forms (the first is the default) |
  | --- | --- |
  | Today, portions cooked (one whole) | Bar, Donut, Pie |
  | Today, portions per dish | Stacked, Side by side, Share (a donut of each dish's share of the portions ordered) |
  | Reports, a day's portions per dish | Stacked, Side by side, 100 %, Share (each dish's share of the portions cooked) |
  | Orders per pickup window (Today and Reports) | Columns, Line, Fill (booked as a share of the places) |
  | Reports, a period's days | Lines, Columns (up to 14 days) |
  | Forecast, the days ahead | Columns, Line (the likely range as a band) |
  | Forecast accuracy | Lines, Columns, Difference (forecast minus ordered, above and below zero) |

  A form whose condition fails is left out of the control: *Share* with fewer than 2 dishes or more than 8, *Columns* for a period longer than 14 days. A **pie or a donut is only for the parts of one whole**, never for days, windows or a forecast, and never has more than 8 slices. There is no 3D, radar or heat map.
- **Pie and donut anatomy:** they start at 12 o'clock and run clockwise. A split keeps its series' fixed order; a share keeps the dishes in the page's order (changed in CH1 from "largest first": the categorical palette can only be checked for colour blindness on neighbouring slots, so sorting by size would put any two colours side by side, and a dish's colour must follow the dish, never its rank). Slices are separated by a 2 px gap in the surface colour. Each slice is labelled outside with its share, and the legend names each part with its value and share (changed in CH1 from a name, value and percent outside each slice: on a 360 px phone the names were cut to "…"); the labels hide when they would overlap. A zero part is not drawn but stays in the legend and the summary. The donut's hole holds the total. A status split keeps its state colours. Dish shares use a new **categorical palette** of 8 tokens in both themes, checked for colour blindness and contrast as every chart token is.
- **Remembered per browser, per chart.** The choice is kept in `localStorage` (a visit-long fallback where storage is unavailable), as the staff rail's state is. A remembered form that is no longer offered falls back to the default without a message. There is no API change.
- **What does not change:** the chart's title, its numbers in words, the table beside it and its CSV export are the same in every form. Only the drawing changes.
- **Motion with meaning:** switching forms morphs the marks into each other (ECharts' universal transition), which shows that the data stayed the same and only its shape changed. It is off under reduced motion, as all chart motion is. If it costs more than 20 kB transferred in the chart chunk, the chart redraws without it.
- **Built behind D51's boundary:** the new forms are option builders in `shared/ui/charts/`, and `echarts.ts` registers the pie series. A control, `cc-chart-choice`, and a store, `ChartChoiceStore`, sit beside them. No page writes an ECharts option.

## Consequences

- `DESIGN.md` *Data* and *Components* say that the form is the viewer's, describe the pie anatomy, the palette and the control, and keep D51's forms as the defaults. README §8.5 lists each chart's forms.
- The chart chunk grows by the pie series and the transition, and the PR that adds them records its size before and after.
- New colour tokens get both themes and their contrast pairs, as D51 requires.
- The end-to-end tests check that a choice survives a reload and that a form's summary matches the table. Specs cover every builder, the store and the control.
- The work comes in three PRs: the foundations, then Today and Reports, then Forecast and the documentation.
