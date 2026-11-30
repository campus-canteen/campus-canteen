import type { CustomSeriesOption } from 'echarts/charts';
import { FoodTone } from '../food';
import { MOTION } from '../motion';
import { ChartTheme } from './chart-theme';
import type { ChartOptions } from './echarts';

/**
 * The option builders (D51): pure functions from our data and the chart theme to ECharts options, with the sentence
 * that says the same numbers in words. They and echarts.ts are the only code that knows ECharts; a page builds a
 * `ChartSpec` here and hands it to `cc-chart`. The anatomy follows DESIGN.md *Data*: the value axis from zero, a
 * hairline grid, thin marks (24 px at most) with a 2 px rounded free end and square where they meet the baseline or
 * each other, a 2 px gap between stacked parts, labels in the text colour (never a series colour), numbers in the
 * display face, a legend only for two series or more.
 */
export interface ChartSpec {
  options: ChartOptions;
  /** The chart's numbers in words: its accessible name and ECharts' aria description. */
  summary: string;
  /** A height that fits the chart's plot (horizontal bars); `cc-chart` falls back to its own. */
  height?: string;
  /**
   * The legend, for two series or more: drawn by `cc-chart` in HTML above the plot, so it wraps like text on a phone
   * instead of covering the plot or scrolling (ECharts' own legend cannot tell the plot how tall it wrapped).
   */
  legend?: LegendItem[];
}

/** How a legend key is drawn: a square (bars), a line or a dashed line (lines), a band (a likely range), a whisker. */
export type LegendMark = 'square' | 'line' | 'dashed' | 'band' | 'whisker';

export interface LegendItem {
  name: string;
  color: string;
  mark: LegendMark;
}

/** What a series is coloured by: a plain series step, the neutral reference, a food category or a state. */
export type SeriesTone = 'series-1' | 'series-2' | 'reference' | Exclude<FoodTone, 'none'> | 'ok' | 'danger' | 'soldout' | 'closed';

export function toneColor(theme: ChartTheme, tone: SeriesTone): string {
  switch (tone) {
    case 'series-1': return theme.series[0];
    case 'series-2': return theme.series[1];
    case 'reference': return theme.reference;
    case 'ok': case 'danger': case 'soldout': case 'closed': return theme.state[tone];
    default: return theme.food[tone];
  }
}

/** The thickest a bar or column is drawn (dataviz: never fill the slot). */
export const BAR_MAX = 24;

/** ECharts' own animation on or off: off under reduced motion (REDUCED_MOTION), whatever the builder said. */
export function withMotion(options: ChartOptions, reduced: boolean): ChartOptions {
  return { ...options, animation: !reduced };
}

/** The height of a horizontal bar chart's plot with `rows` bars: 2.5 rem a row plus its axis, at least 8 rem. */
export function rowsHeight(rows: number): string {
  return `${Math.max(8, rows * 2.5 + 3)}rem`;
}

/** The radius of a mark's free end: 2 px, a touch off square (DESIGN.md *Shapes*); where it meets the baseline it is square. */
export const MARK_RADIUS = 2;

function base(theme: ChartTheme, summary: string): ChartOptions {
  return {
    animationDuration: MOTION.reveal,
    animationDurationUpdate: MOTION.base,
    animationEasing: 'cubicOut',
    aria: { enabled: true, label: { description: summary } },
    textStyle: { fontFamily: theme.font, fontSize: 14, color: theme.muted },
    grid: { left: 8, right: 32, top: 16, bottom: 8, outerBoundsMode: 'same', outerBoundsContain: 'axisLabel' },
    tooltip: {
      trigger: 'axis',
      confine: true,
      backgroundColor: theme.surface,
      borderColor: theme.axis,
      borderWidth: 1,
      borderRadius: 4,
      textStyle: { color: theme.text, fontFamily: theme.font, fontSize: 14 },
      axisPointer: { type: 'shadow', shadowStyle: { color: theme.grid, opacity: 0.6 } }
    }
  };
}

/** The value axis: from zero for bars and columns (their length is the value); a line's may start nearer its data. */
function valueAxis(theme: ChartTheme, fromZero = true) {
  return {
    type: 'value' as const,
    ...(fromZero ? { min: 0 } : { scale: true }),
    minInterval: 1,
    axisLine: { show: false },
    axisTick: { show: false },
    axisLabel: { color: theme.muted, fontFamily: theme.displayFont, fontSize: 14, hideOverlap: true },
    splitLine: { lineStyle: { color: theme.grid, width: 1, type: 'solid' as const } }
  };
}

/** The category axis. Beside horizontal bars a long name breaks onto a second line, so the bars keep their room. */
function categoryAxis(theme: ChartTheme, categories: string[], inverse = false) {
  return {
    type: 'category' as const,
    data: categories,
    inverse,
    axisLine: { lineStyle: { color: theme.axis } },
    axisTick: { show: false },
    axisLabel: { color: theme.text, fontFamily: theme.font, fontSize: 14, ...(inverse ? { width: 140, overflow: 'break' as const } : {}) }
  };
}

function valueLabel(theme: ChartTheme, position: 'right' | 'top' | 'insideBottom', onFill = false) {
  return { show: true, position, color: onFill ? theme.surface : theme.text, fontFamily: theme.displayFont, fontSize: 14, fontWeight: 600 as const };
}

/** One named thing's value (a dish's portions), with an optional word that marks its state ("sold out"). */
export interface BarDatum {
  label: string;
  value: number;
  tone?: SeriesTone;
  note?: string;
}

const named = (datum: { label: string; note?: string }) => (datum.note ? `${datum.label} (${datum.note})` : datum.label);

/** Named things as horizontal bars, first on top, each with its value at the tip (`title`: what is counted). */
export function barChart(config: { title: string; data: BarDatum[]; theme: ChartTheme }): ChartSpec {
  const { title, data, theme } = config;
  const summary = `${title}: ${data.map(datum => `${named(datum)} ${datum.value}`).join(', ')}.`;
  return {
    summary,
    height: rowsHeight(data.length),
    options: {
      ...base(theme, summary),
      xAxis: valueAxis(theme),
      yAxis: categoryAxis(theme, data.map(named), true),
      series: [{
        type: 'bar',
        name: title,
        barMaxWidth: BAR_MAX,
        itemStyle: { borderRadius: [0, MARK_RADIUS, MARK_RADIUS, 0] },
        label: valueLabel(theme, 'right'),
        data: data.map(datum => ({ value: datum.value, itemStyle: { color: toneColor(theme, datum.tone ?? 'series-1') } }))
      }]
    }
  };
}

/** A likely range around a value (the forecast's interval). */
export interface Range {
  lower: number;
  upper: number;
}

/**
 * Time slots or days as columns, left to right. Optional: each column's likely range as a whisker; a capacity drawn
 * as the track behind each column (booked of capacity); one column marked (`highlight`, the window now, named in the
 * legend by `highlightName`) in the strong step while the rest take the light one.
 */
export function columnChart(config: {
  title: string; valueName: string; categories: string[]; values: number[]; theme: ChartTheme;
  ranges?: (Range | null)[]; capacity?: number[]; highlight?: number; highlightName?: string;
}): ChartSpec {
  const { title, valueName, categories, values, theme, ranges, capacity, highlight, highlightName = 'Now' } = config;
  const whiskers = (ranges ?? []).flatMap((range, index) => (range && range.lower < range.upper ? [[index, range.lower, range.upper]] : []));
  const marked = highlight !== undefined;
  const legend: LegendItem[] = [
    ...(capacity ? [{ name: 'Capacity', color: theme.grid, mark: 'square' as const }] : []),
    { name: valueName, color: marked ? theme.series[1] : theme.series[0], mark: 'square' },
    ...(marked ? [{ name: highlightName, color: theme.series[0], mark: 'square' as const }] : []),
    ...(whiskers.length ? [{ name: 'Likely range', color: theme.text, mark: 'whisker' as const }] : [])
  ];
  const summary = `${title}: ${categories.map((category, index) => {
    const range = ranges?.[index];
    const of = capacity ? ` of ${capacity[index]}` : '';
    const likely = range && range.lower < range.upper ? ` (likely ${range.lower} to ${range.upper})` : '';
    return `${category} ${values[index]}${of}${likely}`;
  }).join(', ')}.`;
  const colour = (index: number) => toneColor(theme, highlight === undefined || highlight === index ? 'series-1' : 'series-2');
  return {
    summary,
    ...(legend.length > 1 ? { legend } : {}),
    options: {
      ...base(theme, summary),
      xAxis: categoryAxis(theme, categories),
      yAxis: valueAxis(theme),
      series: [
        ...(capacity ? [{
          type: 'bar' as const, name: 'Capacity', data: capacity, barMaxWidth: BAR_MAX, barGap: '-100%', z: 1,
          itemStyle: { color: theme.grid, borderRadius: [MARK_RADIUS, MARK_RADIUS, 0, 0] }
        }] : []),
        {
          type: 'bar' as const, name: valueName, barMaxWidth: BAR_MAX, z: 2,
          itemStyle: { color: theme.series[0], borderRadius: [MARK_RADIUS, MARK_RADIUS, 0, 0] },
          // With whiskers over the columns, the value sits at the column's foot, clear of the whisker.
          label: whiskers.length ? valueLabel(theme, 'insideBottom', true) : valueLabel(theme, 'top'),
          data: values.map((value, index) => ({ value, itemStyle: { color: colour(index) } }))
        },
        ...(whiskers.length ? [whiskerSeries(theme, whiskers)] : [])
      ]
    }
  };
}

/** A range as a vertical whisker with caps, in the text colour, over its column. */
function whiskerSeries(theme: ChartTheme, data: number[][]): CustomSeriesOption {
  return {
    type: 'custom',
    name: 'Likely range',
    z: 3,
    itemStyle: { color: theme.text },
    encode: { x: 0, y: [1, 2] },
    data,
    renderItem: (_params, api) => {
      const [x, low] = api.coord([api.value(0), api.value(1)]);
      const [, high] = api.coord([api.value(0), api.value(2)]);
      const style = { stroke: theme.text, lineWidth: 2 };
      return {
        type: 'group',
        children: [
          { type: 'line', shape: { x1: x, y1: low, x2: x, y2: high }, style },
          { type: 'line', shape: { x1: x - 6, y1: low, x2: x + 6, y2: low }, style },
          { type: 'line', shape: { x1: x - 6, y1: high, x2: x + 6, y2: high }, style }
        ]
      };
    }
  };
}

/** A series of a stacked bar or a line: its name, values and colour. */
export interface SeriesData {
  name: string;
  values: (number | null)[];
  tone: SeriesTone;
}

/** Each named thing (a dish) as one bar split into parts (picked up, no-show, to collect, left), with a legend. */
export function stackedBar(config: { title: string; categories: string[]; series: SeriesData[]; theme: ChartTheme }): ChartSpec {
  const { title, categories, series, theme } = config;
  const summary = `${title}: ${categories.map((category, index) =>
    `${category}: ${series.map(part => `${part.name.toLowerCase()} ${part.values[index] ?? 0}`).join(', ')}`).join('; ')}.`;
  return {
    summary,
    height: rowsHeight(categories.length),
    legend: series.map(part => ({ name: part.name, color: toneColor(theme, part.tone), mark: 'square' as const })),
    options: {
      ...base(theme, summary),
      xAxis: valueAxis(theme),
      yAxis: categoryAxis(theme, categories, true),
      series: series.map(part => ({
        type: 'bar' as const,
        name: part.name,
        stack: 'total',
        barMaxWidth: BAR_MAX,
        // The 2 px gap between parts is the panel's own colour (dataviz: the surface gap, never a drawn border). The parts
        // stay square, where they meet each other and at the ends, so the bar reads as one whole and no part as a pill.
        itemStyle: { color: toneColor(theme, part.tone), borderColor: theme.surface, borderWidth: 2, borderRadius: 0 },
        data: part.values
      }))
    }
  };
}

/**
 * Values over days as lines, with a legend. A `dashed` series is a projection or a reference (a forecast, the
 * baseline). An optional band is a likely range, drawn as a light wash of the first step.
 */
export function lineChart(config: {
  title: string; categories: string[]; series: (SeriesData & { dashed?: boolean })[]; theme: ChartTheme;
  band?: { name: string; lower: number[]; upper: number[] };
}): ChartSpec {
  const { title, categories, series, theme, band } = config;
  const summary = `${title}: ${categories.map((category, index) =>
    `${category}: ${series.map(line => `${line.name.toLowerCase()} ${line.values[index] ?? 'none'}`).join(', ')}`).join('; ')}.`;
  const bandSeries = band ? [
    { type: 'line' as const, name: `${band.name} (low)`, stack: 'band', data: band.lower, symbol: 'none', silent: true,
      lineStyle: { opacity: 0 }, tooltip: { show: false } },
    { type: 'line' as const, name: band.name, stack: 'band', data: band.upper.map((upper, index) => upper - band.lower[index]),
      symbol: 'none', silent: true, lineStyle: { opacity: 0 },
      areaStyle: { color: theme.series[0], opacity: 0.12 }, tooltip: { show: false } }
  ] : [];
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
      series: [
        ...bandSeries,
        ...series.map(line => ({
          type: 'line' as const,
          name: line.name,
          data: line.values,
          symbol: 'circle',
          symbolSize: 8,
          showSymbol: categories.length <= 31,
          lineStyle: { width: 2, color: toneColor(theme, line.tone), type: line.dashed ? 'dashed' as const : 'solid' as const, cap: 'round' as const },
          itemStyle: { color: toneColor(theme, line.tone), borderColor: theme.surface, borderWidth: 2 },
          z: 3
        }))
      ]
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
