import { FoodTone } from '../food';
import { MOTION } from '../motion';
import { ChartTheme } from './chart-theme';
import type { ChartOptions } from './echarts';

/**
 * What every option builder shares (D51): the spec a builder returns, the tones, the axes, the labels and the words.
 * The builders live by chart kind beside it (bar-charts.ts, column-charts.ts, line-charts.ts, pie-chart.ts), and
 * chart-options.ts is the one place pages import them from.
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
  /**
   * What to draw first when the chart animates, before `options` (D54): the same chart without what should arrive
   * after the marks (a pie's shares and its total, which otherwise stood beside an empty ring while it grew or
   * morphed). `cc-chart` draws it, then merges `options` when ECharts has ended its animations, and ECharts fades in
   * the labels it had not drawn; under reduced motion it draws `options` alone.
   */
  enter?: ChartOptions;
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

/** A legend key drawn as a square, for a series of bars or columns. */
export function squareKey(name: string, color: string): LegendItem {
  return { name, color, mark: 'square' };
}

/** The thickest a bar or column is drawn (dataviz: never fill the slot). */
export const BAR_MAX = 24;

/** The radius of a mark's free end: 2 px, a touch off square (DESIGN.md *Shapes*); where it meets the baseline it is square. */
export const MARK_RADIUS = 2;

/** A column's corners: rounded at its free top end, square at the baseline (a new array each time: ECharts keeps it). */
export const columnTop = (): number[] => [MARK_RADIUS, MARK_RADIUS, 0, 0];

/** A horizontal bar's corners: rounded at its free right end, square at the baseline. */
export const barEnd = (): number[] => [0, MARK_RADIUS, MARK_RADIUS, 0];

/**
 * ECharts' own animation on or off: off under reduced motion (REDUCED_MOTION), whatever the builder said. With motion,
 * every series also takes part in the universal transition (D54): when the viewer switches a chart's form, the marks of
 * the old form morph into the new one's, which shows the numbers stayed the same and only their shape changed.
 */
export function withMotion(options: ChartOptions, reduced: boolean): ChartOptions {
  const series = options['series'];
  const morph = { universalTransition: { enabled: !reduced, divideShape: 'clone' as const } };
  return {
    ...options,
    animation: !reduced,
    ...(Array.isArray(series) ? { series: series.map(item => ({ ...item, ...morph })) as ChartOptions['series'] } : {})
  };
}

/**
 * Whole percents of a total that add up to 100 (the largest remainders get the leftover points), so the slices' words
 * never read 33 + 33 + 33. A zero total gives zeros.
 */
export function percents(values: number[]): number[] {
  const total = values.reduce((sum, value) => sum + value, 0);
  if (total <= 0) return values.map(() => 0);
  const exact = values.map(value => (value / total) * 100);
  const result = exact.map(Math.floor);
  const order = exact.map((value, index) => [value - result[index], index]).sort((a, b) => b[0] - a[0] || a[1] - b[1]);
  const missing = 100 - result.reduce((sum, value) => sum + value, 0);
  for (let point = 0; point < missing; point++) result[order[point][1]]++;
  return result;
}

/** The height of a horizontal bar chart's plot with `rows` bars: 2.5 rem a row plus its axis, at least 8 rem. */
export function rowsHeight(rows: number): string {
  return `${Math.max(8, rows * 2.5 + 3)}rem`;
}

/** What every chart's options start from: the motion, the summary for screen readers, the text, the grid, the tooltip. */
export function base(theme: ChartTheme, summary: string): ChartOptions {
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
      // The pointer can move onto the tooltip without it going (WCAG 1.4.13); Escape puts it away (cc-chart).
      enterable: true,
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
export function valueAxis(theme: ChartTheme, fromZero = true) {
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

/** A value axis from 0 to 100 %. */
export function percentAxis(theme: ChartTheme) {
  return { ...valueAxis(theme), max: 100, axisLabel: { ...valueAxis(theme).axisLabel, formatter: '{value} %' } };
}

/** The category axis. Beside horizontal bars a long name breaks onto a second line, so the bars keep their room. */
export function categoryAxis(theme: ChartTheme, categories: string[], inverse = false) {
  return {
    type: 'category' as const,
    data: categories,
    inverse,
    axisLine: { lineStyle: { color: theme.axis } },
    axisTick: { show: false },
    axisLabel: { color: theme.text, fontFamily: theme.font, fontSize: 14, ...(inverse ? { width: 140, overflow: 'break' as const } : {}) }
  };
}

/** A value written on its mark, in the text colour (or the panel's on a filled mark), in the display face. */
export function valueLabel(theme: ChartTheme, position: 'right' | 'top' | 'bottom' | 'insideBottom', onFill = false) {
  return { show: true, position, color: onFill ? theme.surface : theme.text, fontFamily: theme.displayFont, fontSize: 14, fontWeight: 600 as const };
}

/** One named thing's value (a dish's portions), with an optional word that marks its state ("sold out"). */
export interface BarDatum {
  label: string;
  value: number;
  tone?: SeriesTone;
  note?: string;
}

/** A likely range around a value (the forecast's interval). */
export interface Range {
  lower: number;
  upper: number;
}

/** A series of a stacked bar or a line: its name, values and colour. */
export interface SeriesData {
  name: string;
  values: (number | null)[];
  tone: SeriesTone;
}

/**
 * The words the builders add themselves (D57): legend names, *Full* on a column, and the joints of a summary. Each
 * joint is a whole phrase with its numbers ("12 of 20", "(likely 350 to 460)"), so a language can reorder it.
 */
export const WORDS = {
  now: $localize`:@@chart.now:Now`,
  capacity: $localize`:@@chart.capacity:Capacity`,
  likelyRange: $localize`:@@chart.likelyRange:Likely range`,
  places: $localize`:@@chart.places:Places`,
  full: $localize`:@@chart.full:Full`,
  fullInSentence: $localize`:@@chart.fullInSentence:full`,
  inAll: $localize`:@@chart.inAll:in all`,
  none: $localize`:@@chart.none:none`
};

/** "(likely 350 to 460)": a likely range in a summary. */
export function likelyText(lower: number, upper: number): string {
  return $localize`:@@chart.likely:(likely ${lower}:lower: to ${upper}:upper:)`;
}

/** " (likely 350 to 460)" after a value when the range is one (lower below upper), else nothing. */
export function likelySuffix(lower: number | undefined, upper: number | undefined): string {
  return lower !== undefined && upper !== undefined && lower < upper ? ` ${likelyText(lower, upper)}` : '';
}

/** A thing's name, with its state after it in brackets when it has one: "Sarmale (sold out)". */
export const named = (datum: { label: string; note?: string }) => (datum.note ? `${datum.label} (${datum.note})` : datum.label);

/** A signed number in words: "+3", "−2" (a minus sign, not a hyphen), "0". */
export function signed(value: number): string {
  return value > 0 ? `+${value}` : minus(value);
}

/** A number with a minus sign (−2), not a hyphen, as below zero on the diverging axis. */
export function minus(value: number): string {
  return value < 0 ? `−${-value}` : `${value}`;
}
