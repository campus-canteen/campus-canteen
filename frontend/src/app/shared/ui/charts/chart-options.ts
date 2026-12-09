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

/** The thickest a bar or column is drawn (dataviz: never fill the slot). */
export const BAR_MAX = 24;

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

function valueLabel(theme: ChartTheme, position: 'right' | 'top' | 'bottom' | 'insideBottom', onFill = false) {
  return { show: true, position, color: onFill ? theme.surface : theme.text, fontFamily: theme.displayFont, fontSize: 14, fontWeight: 600 as const };
}

/** One named thing's value (a dish's portions), with an optional word that marks its state ("sold out"). */
export interface BarDatum {
  label: string;
  value: number;
  tone?: SeriesTone;
  note?: string;
}

/**
 * The words the builders add themselves (D57): legend names, *Full* on a column, and the joints of a summary. Each
 * joint is a whole phrase with its numbers ("12 of 20", "(likely 350 to 460)"), so a language can reorder it.
 */
const WORDS = {
  now: $localize`:@@chart.now:Now`,
  capacity: $localize`:@@chart.capacity:Capacity`,
  likelyRange: $localize`:@@chart.likelyRange:Likely range`,
  places: $localize`:@@chart.places:Places`,
  full: $localize`:@@chart.full:Full`,
  fullInSentence: $localize`:@@chart.fullInSentence:full`,
  inAll: $localize`:@@chart.inAll:in all`,
  none: $localize`:@@chart.none:none`
};

/** "12 of 20": a value out of a whole. */
function outOf(value: number, whole: number): string {
  return $localize`:@@chart.outOf:${value}:value: of ${whole}:whole:`;
}

/** "(likely 350 to 460)": a likely range in a summary. */
function likelyText(lower: number, upper: number): string {
  return $localize`:@@chart.likely:(likely ${lower}:lower: to ${upper}:upper:)`;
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
  const { title, valueName, categories, values, theme, ranges, capacity, highlight, highlightName = WORDS.now } = config;
  const whiskers = (ranges ?? []).flatMap((range, index) => (range && range.lower < range.upper ? [[index, range.lower, range.upper]] : []));
  const marked = highlight !== undefined;
  const legend: LegendItem[] = [
    ...(capacity ? [{ name: WORDS.capacity, color: theme.grid, mark: 'square' as const }] : []),
    { name: valueName, color: marked ? theme.series[1] : theme.series[0], mark: 'square' },
    ...(marked ? [{ name: highlightName, color: theme.series[0], mark: 'square' as const }] : []),
    ...(whiskers.length ? [{ name: WORDS.likelyRange, color: theme.text, mark: 'whisker' as const }] : [])
  ];
  const summary = `${title}: ${categories.map((category, index) => {
    const range = ranges?.[index];
    const value = capacity ? outOf(values[index], capacity[index]) : `${values[index]}`;
    const likely = range && range.lower < range.upper ? ` ${likelyText(range.lower, range.upper)}` : '';
    return `${category} ${value}${likely}`;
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
          type: 'bar' as const, name: WORDS.capacity, data: capacity, barMaxWidth: BAR_MAX, barGap: '-100%', z: 1,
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
    name: WORDS.likelyRange,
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
  const summary = partsSummary(title, categories, series);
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
 * baseline). An optional band is a likely range, drawn as a light wash of the first step and said in the summary as
 * the columns' whiskers are, "(likely 350 to 460)", on each day it is a range.
 */
export function lineChart(config: {
  title: string; categories: string[]; series: (SeriesData & { dashed?: boolean })[]; theme: ChartTheme;
  band?: { name: string; lower: number[]; upper: number[] };
}): ChartSpec {
  const { title, categories, series, theme, band } = config;
  const likely = (index: number) => (band && band.lower[index] < band.upper[index] ? ` ${likelyText(band.lower[index], band.upper[index])}` : '');
  const summary = `${title}: ${categories.map((category, index) =>
    `${category}: ${series.map(line => `${line.name.toLowerCase()} ${line.values[index] ?? WORDS.none}`).join(', ')}${likely(index)}`).join('; ')}.`;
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

/** The most slices a pie or a donut is drawn with (D54): past eight, a part is too thin to read and the palette ends. */
export const PIE_MAX = 8;

/** Whether parts can be a pie or a donut (D54): two parts at least, eight at most. */
export function fitsPie(parts: number): boolean {
  return parts >= 2 && parts <= PIE_MAX;
}

/**
 * The parts of one whole as a pie or, with `donut`, a ring whose hole holds the total (`totalLabel` names it: "cooked").
 * D54's anatomy: from 12 o'clock, clockwise, the parts in the order given (a status split keeps its fixed order; dishes
 * keep the page's, so the colour of a dish and its neighbours stay put: the palette is checked for colour blindness on
 * neighbouring slots only); a 2 px gap in the panel's colour between slices; each slice's share outside it, short enough
 * for a phone, and the legend (HTML, wrapping) naming each part with its value and share, in the slices' order; a zero
 * part not drawn but kept in the legend and the words. A part with a `tone` takes it (a state); the
 * others take the categorical palette by their place in the list. More than PIE_MAX parts is a page's mistake: it
 * should not offer the form (`fitsPie`).
 */
export function pieChart(config: { title: string; parts: BarDatum[]; theme: ChartTheme; donut?: boolean; totalLabel?: string }): ChartSpec {
  const { title, parts, theme, donut = false, totalLabel = WORDS.inAll } = config;
  if (parts.length > PIE_MAX) throw new RangeError(`A pie has at most ${PIE_MAX} parts, not ${parts.length}.`);
  const total = parts.reduce((sum, part) => sum + part.value, 0);
  const shares = percents(parts.map(part => part.value));
  const colour = (part: BarDatum, index: number) => (part.tone ? toneColor(theme, part.tone) : theme.categorical[index]);
  const summary = `${title}, ${total} ${totalLabel}: ${parts.map((part, index) => `${named(part)} ${part.value} (${shares[index]} %)`).join(', ')}.`;
  const options = base(theme, summary);
  // `shown` is false only for the `enter` frame: the shares, their leader lines and the total in the hole are left out
  // until the slices are in, then drawn, which ECharts fades in (it fades in a label it had not drawn, not a change of
  // opacity, CH3's shots).
  const build = (shown: boolean): ChartOptions => ({
    ...options,
    tooltip: { ...options.tooltip, trigger: 'item' },
    series: [
      {
        type: 'pie' as const,
        name: title,
        radius: donut ? ['44%', '64%'] : [0, '64%'],
        center: ['50%', '50%'],
        startAngle: 90,
        clockwise: true,
        avoidLabelOverlap: true,
        labelLayout: { hideOverlap: true },
        // The gap between slices is the panel's own colour (as the stacked bar's); slices stay square-edged.
        itemStyle: { borderColor: theme.surface, borderWidth: 2, borderRadius: 0 },
        emptyCircleStyle: { color: theme.grid },
        labelLine: { show: shown, length: 6, length2: 6, lineStyle: { color: theme.axis, width: 1 } },
        data: parts.flatMap((part, index) => (part.value > 0 ? [{
          value: part.value,
          name: named(part),
          itemStyle: { color: colour(part, index) },
          label: { show: shown, color: theme.text, fontFamily: theme.displayFont, fontSize: 14, fontWeight: 600 as const, formatter: `${shares[index]} %` }
        }] : []))
      },
      ...(donut ? [{
        type: 'pie' as const, name: totalLabel, silent: true, radius: [0, '1%'], center: ['50%', '50%'],
        tooltip: { show: false }, labelLine: { show: false }, itemStyle: { color: 'transparent' }, emptyCircleStyle: { color: 'transparent' },
        label: {
          show: shown, position: 'center' as const, formatter: `{total|${total}}\n{label|${totalLabel}}`,
          rich: {
            total: { color: theme.text, fontFamily: theme.displayFont, fontSize: 28, fontWeight: 600 as const, lineHeight: 32 },
            label: { color: theme.muted, fontFamily: theme.font, fontSize: 14, lineHeight: 20 }
          }
        },
        data: [{ value: 1, name: totalLabel }]
      }] : [])
    ]
  });
  return {
    summary,
    height: '18rem',
    legend: parts.map((part, index) => ({ name: `${named(part)} ${part.value} (${shares[index]} %)`, color: colour(part, index), mark: 'square' as const })),
    options: build(true),
    enter: build(false)
  };
}

/** The parts of each named thing in words: "Ciorbă: picked up 3, left 2; Sarmale: …" (stacked and side by side). */
function partsSummary(title: string, categories: string[], series: SeriesData[]): string {
  return `${title}: ${categories.map((category, index) =>
    `${category}: ${series.map(part => `${part.name.toLowerCase()} ${part.values[index] ?? 0}`).join(', ')}`).join('; ')}.`;
}

/**
 * Each named thing's parts side by side instead of stacked (D54's *Side by side*), so each part reads from the same
 * baseline. `horizontal` for named things (dishes, the first on top, each bar with its value at its tip); otherwise
 * columns per day (no value labels: too many to read, the table beside says them).
 */
export function groupedBars(config: { title: string; categories: string[]; series: SeriesData[]; theme: ChartTheme; horizontal?: boolean }): ChartSpec {
  const { title, categories, series, theme, horizontal = false } = config;
  const summary = partsSummary(title, categories, series);
  const bars = series.map(part => ({
    type: 'bar' as const,
    name: part.name,
    barMaxWidth: BAR_MAX,
    barGap: '15%',
    itemStyle: {
      color: toneColor(theme, part.tone),
      borderRadius: horizontal ? [0, MARK_RADIUS, MARK_RADIUS, 0] : [MARK_RADIUS, MARK_RADIUS, 0, 0]
    },
    ...(horizontal ? { label: valueLabel(theme, 'right') } : {}),
    data: part.values
  }));
  return {
    summary,
    ...(horizontal ? { height: `${Math.max(8, categories.length * (series.length + 1) * 0.9 + 3)}rem` } : {}),
    ...(series.length > 1 ? { legend: series.map(part => ({ name: part.name, color: toneColor(theme, part.tone), mark: 'square' as const })) } : {}),
    options: {
      ...base(theme, summary),
      ...(horizontal
        ? { xAxis: valueAxis(theme), yAxis: categoryAxis(theme, categories, true) }
        : { xAxis: categoryAxis(theme, categories), yAxis: valueAxis(theme) }),
      series: bars
    }
  };
}

/** A value axis from 0 to 100 %. */
function percentAxis(theme: ChartTheme) {
  return { ...valueAxis(theme), max: 100, axisLabel: { ...valueAxis(theme).axisLabel, formatter: '{value} %' } };
}

/**
 * Each named thing as one bar of its own whole, 100 % long, split into its parts' shares (D54's *100 %*): the mix of
 * each dish compares, whatever its size. The words keep the counts and add the shares; a thing with nothing in it is
 * an empty bar.
 */
export function percentBars(config: { title: string; categories: string[]; series: SeriesData[]; theme: ChartTheme }): ChartSpec {
  const { title, categories, series, theme } = config;
  const shares = categories.map((_, index) => percents(series.map(part => part.values[index] ?? 0)));
  const summary = `${title}: ${categories.map((category, index) =>
    `${category}: ${series.map((part, which) => `${part.name.toLowerCase()} ${part.values[index] ?? 0} (${shares[index][which]} %)`).join(', ')}`).join('; ')}.`;
  return {
    summary,
    height: rowsHeight(categories.length),
    legend: series.map(part => ({ name: part.name, color: toneColor(theme, part.tone), mark: 'square' as const })),
    options: {
      ...base(theme, summary),
      xAxis: percentAxis(theme),
      yAxis: categoryAxis(theme, categories, true),
      series: series.map((part, which) => ({
        type: 'bar' as const,
        name: part.name,
        stack: 'total',
        barMaxWidth: BAR_MAX,
        itemStyle: { color: toneColor(theme, part.tone), borderColor: theme.surface, borderWidth: 2, borderRadius: 0 },
        data: categories.map((_, index) => shares[index][which])
      }))
    }
  };
}

/**
 * Each time slot's booked places as a share of its places, 0 to 100 % (D54's *Fill*), drawn over a full-height track,
 * with the share at the top or *Full* in words. As `columnChart`, one column may be marked (the window now).
 */
export function fillColumns(config: {
  title: string; valueName: string; categories: string[]; booked: number[]; places: number[]; theme: ChartTheme;
  highlight?: number; highlightName?: string;
}): ChartSpec {
  const { title, valueName, categories, booked, places, theme, highlight, highlightName = WORDS.now } = config;
  const share = (index: number) => (places[index] > 0 ? Math.min(100, Math.round((booked[index] / places[index]) * 100)) : 0);
  const full = (index: number) => places[index] > 0 && booked[index] >= places[index];
  const marked = highlight !== undefined;
  const summary = `${title}: ${categories.map((category, index) =>
    `${category} ${outOf(booked[index], places[index])} (${full(index) ? WORDS.fullInSentence : `${share(index)} %`})`).join(', ')}.`;
  const colour = (index: number) => toneColor(theme, highlight === undefined || highlight === index ? 'series-1' : 'series-2');
  return {
    summary,
    legend: [
      { name: WORDS.places, color: theme.grid, mark: 'square' },
      { name: valueName, color: marked ? theme.series[1] : theme.series[0], mark: 'square' },
      ...(marked ? [{ name: highlightName, color: theme.series[0], mark: 'square' as const }] : [])
    ],
    options: {
      ...base(theme, summary),
      xAxis: categoryAxis(theme, categories),
      yAxis: percentAxis(theme),
      series: [
        {
          type: 'bar' as const, name: WORDS.places, data: categories.map(() => 100), barMaxWidth: BAR_MAX, barGap: '-100%', z: 1,
          silent: true, tooltip: { show: false }, itemStyle: { color: theme.grid, borderRadius: [MARK_RADIUS, MARK_RADIUS, 0, 0] }
        },
        {
          type: 'bar' as const, name: valueName, barMaxWidth: BAR_MAX, z: 2,
          itemStyle: { color: theme.series[0], borderRadius: [MARK_RADIUS, MARK_RADIUS, 0, 0] },
          data: categories.map((_, index) => ({
            value: share(index),
            itemStyle: { color: colour(index) },
            label: { ...valueLabel(theme, 'top'), formatter: full(index) ? WORDS.full : `${share(index)} %` }
          }))
        }
      ]
    }
  };
}

/** A signed number in words: "+3", "−2" (a minus sign, not a hyphen), "0". */
export function signed(value: number): string {
  return value > 0 ? `+${value}` : minus(value);
}

/** A number with a minus sign (−2), not a hyphen, as below zero on the diverging axis. */
function minus(value: number): string {
  return value < 0 ? `−${-value}` : `${value}`;
}

/**
 * Days as columns above and below zero (D54's *Difference*: forecast minus ordered), the only diverging axis: above is
 * `overName` (the forecast said more), below `underName`, each in its own step, with the signed value at the free end.
 */
export function divergingColumns(config: {
  title: string; categories: string[]; values: number[]; theme: ChartTheme; overName: string; underName: string;
}): ChartSpec {
  const { title, categories, values, theme, overName, underName } = config;
  const summary = `${title}: ${categories.map((category, index) => {
    const value = values[index];
    return `${category} ${signed(value)}${value > 0 ? ` (${overName.toLowerCase()})` : value < 0 ? ` (${underName.toLowerCase()})` : ''}`;
  }).join(', ')}.`;
  return {
    summary,
    legend: [
      { name: overName, color: theme.series[0], mark: 'square' },
      { name: underName, color: theme.series[1], mark: 'square' }
    ],
    options: {
      ...base(theme, summary),
      xAxis: categoryAxis(theme, categories),
      // Not from zero: the axis takes in the values below it too, and the category axis sits on zero.
      yAxis: { ...valueAxis(theme), min: undefined, axisLabel: { ...valueAxis(theme).axisLabel, formatter: minus } },
      series: [{
        type: 'bar' as const,
        name: title,
        barMaxWidth: BAR_MAX,
        data: values.map(value => ({
          value,
          itemStyle: {
            color: value < 0 ? theme.series[1] : theme.series[0],
            borderRadius: value < 0 ? [0, 0, MARK_RADIUS, MARK_RADIUS] : [MARK_RADIUS, MARK_RADIUS, 0, 0]
          },
          label: { ...valueLabel(theme, value < 0 ? 'bottom' : 'top'), formatter: signed(value) }
        }))
      }]
    }
  };
}
