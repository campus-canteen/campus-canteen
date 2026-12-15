/**
 * The option builders (D51): pure functions from our data and the chart theme to ECharts options, with the sentence
 * that says the same numbers in words. They and echarts.ts are the only code that knows ECharts; a page builds a
 * `ChartSpec` here and hands it to `cc-chart`. The anatomy follows DESIGN.md *Data*: the value axis from zero, a
 * hairline grid, thin marks (24 px at most) with a 2 px rounded free end and square where they meet the baseline or
 * each other, a 2 px gap between stacked parts, labels in the text colour (never a series colour), numbers in the
 * display face, a legend only for two series or more.
 *
 * This file is where pages import them from; they live by chart kind beside it (teacher's review MIN-02): what they
 * share in chart-base.ts, then bar-charts.ts, column-charts.ts, line-charts.ts and pie-chart.ts.
 */
export type { BarDatum, ChartSpec, LegendItem, LegendMark, Range, SeriesData, SeriesTone } from './chart-base';
export { BAR_MAX, MARK_RADIUS, percents, rowsHeight, signed, toneColor, withMotion } from './chart-base';
export { barChart, groupedBars, percentBars, stackedBar } from './bar-charts';
export { columnChart, divergingColumns, fillColumns } from './column-charts';
export type { Band, LineData } from './line-charts';
export { lineChart, sparkline } from './line-charts';
export { PIE_MAX, fitsPie, pieChart } from './pie-chart';
