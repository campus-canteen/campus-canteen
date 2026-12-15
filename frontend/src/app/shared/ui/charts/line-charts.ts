import { MOTION } from '../motion';
import { ChartSpec, LegendItem, SeriesData, WORDS, base, categoryAxis, likelySuffix, toneColor, valueAxis } from './chart-base';
import { ChartTheme } from './chart-theme';

/** A line of `lineChart`: a `dashed` one is a projection or a reference (a forecast, the baseline). */
export type LineData = SeriesData & { dashed?: boolean };

/** A likely range under the lines: its name and each day's bounds. */
export interface Band {
  name: string;
  lower: number[];
  upper: number[];
}

/** Each day's values in words, then its likely range where the band is one: "Mon: ordered 300, forecast 320 (likely …)". */
function lineSummary(title: string, categories: string[], series: LineData[], band?: Band): string {
  return `${title}: ${categories.map((category, index) =>
    `${category}: ${series.map(line => `${line.name.toLowerCase()} ${line.values[index] ?? WORDS.none}`).join(', ')}${likelySuffix(band?.lower[index], band?.upper[index])}`).join('; ')}.`;
}

/** The band as two stacked, invisible lines whose gap is a light wash of the first step, out of the tooltip. */
function bandSeries(theme: ChartTheme, band: Band) {
  return [
    { type: 'line' as const, name: `${band.name} (low)`, stack: 'band', data: band.lower, symbol: 'none', silent: true,
      lineStyle: { opacity: 0 }, tooltip: { show: false } },
    { type: 'line' as const, name: band.name, stack: 'band', data: band.upper.map((upper, index) => upper - band.lower[index]),
      symbol: 'none', silent: true, lineStyle: { opacity: 0 },
      areaStyle: { color: theme.series[0], opacity: 0.12 }, tooltip: { show: false } }
  ];
}

/** One line, 2 px, dashed for a reference, its dots ringed in the panel's colour (shown up to a month of days). */
function lineSeries(theme: ChartTheme, line: LineData, days: number) {
  const color = toneColor(theme, line.tone);
  return {
    type: 'line' as const,
    name: line.name,
    data: line.values,
    symbol: 'circle',
    symbolSize: 8,
    showSymbol: days <= 31,
    lineStyle: { width: 2, color, type: line.dashed ? 'dashed' as const : 'solid' as const, cap: 'round' as const },
    itemStyle: { color, borderColor: theme.surface, borderWidth: 2 },
    z: 3
  };
}

/**
 * Values over days as lines, with a legend. A `dashed` series is a projection or a reference (a forecast, the
 * baseline). An optional band is a likely range, drawn as a light wash of the first step and said in the summary as
 * the columns' whiskers are, "(likely 350 to 460)", on each day it is a range.
 */
export function lineChart(config: { title: string; categories: string[]; series: LineData[]; theme: ChartTheme; band?: Band }): ChartSpec {
  const { title, categories, series, theme, band } = config;
  const summary = lineSummary(title, categories, series, band);
  const options = base(theme, summary);
  const legend: LegendItem[] = [
    ...series.map(line => ({ name: line.name, color: toneColor(theme, line.tone), mark: line.dashed ? 'dashed' as const : 'line' as const })),
    ...(band ? [{ name: band.name, color: theme.series[0], mark: 'band' as const }] : [])
  ];
  return {
    summary,
    ...(legend.length > 1 ? { legend } : {}),
    options: {
      ...options,
      tooltip: { ...options.tooltip, axisPointer: { type: 'line', lineStyle: { color: theme.axis, width: 1 } } },
      xAxis: { ...categoryAxis(theme, categories), boundaryGap: false },
      yAxis: valueAxis(theme, false),
      series: [...(band ? bandSeries(theme, band) : []), ...series.map(line => lineSeries(theme, line, categories.length))]
    }
  };
}

/** A small trend without axes for a KPI tile: a muted line, its last point marked in the strong step. */
export function sparkline(config: { title: string; values: number[]; theme: ChartTheme }): ChartSpec {
  const { title, values, theme } = config;
  const summary = `${title}: ${values.join(', ')}.`;
  const last = values.length - 1;
  return {
    summary,
    options: {
      animationDuration: MOTION.reveal,
      animationEasing: 'cubicOut',
      aria: { enabled: true, label: { description: summary } },
      tooltip: { show: false },
      grid: { left: 6, right: 6, top: 6, bottom: 6 },
      xAxis: { type: 'category', show: false, boundaryGap: false, data: values.map((_, index) => String(index)) },
      yAxis: { type: 'value', show: false, scale: true },
      series: [{
        type: 'line',
        silent: true,
        symbol: 'none',
        showSymbol: true,
        lineStyle: { width: 2, color: theme.muted, cap: 'round' },
        data: values.map((value, index) => (index === last
          ? { value, symbol: 'circle', symbolSize: 8, itemStyle: { color: theme.series[0], borderColor: theme.surface, borderWidth: 2 } }
          : value))
      }]
    }
  };
}
