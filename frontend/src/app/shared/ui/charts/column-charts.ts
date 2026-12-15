import type { CustomSeriesOption } from 'echarts/charts';
import {
  BAR_MAX, ChartSpec, LegendItem, MARK_RADIUS, Range, WORDS, base, categoryAxis, columnTop, likelySuffix, minus, percentAxis,
  signed, squareKey, toneColor, valueAxis, valueLabel
} from './chart-base';
import { ChartTheme } from './chart-theme';

/** "12 of 20": a value out of a whole. */
function outOf(value: number, whole: number): string {
  return $localize`:@@chart.outOf:${value}:value: of ${whole}:whole:`;
}

/** Each column's colour: the strong step for all, or, with one column marked, for it alone and the light step for the rest. */
function markedColour(theme: ChartTheme, highlight: number | undefined): (index: number) => string {
  return index => toneColor(theme, highlight === undefined || highlight === index ? 'series-1' : 'series-2');
}

/** The value's legend key, and the marked column's after it when one is marked (it takes the strong step). */
function markedLegend(theme: ChartTheme, valueName: string, highlight: number | undefined, highlightName: string): LegendItem[] {
  return highlight === undefined
    ? [squareKey(valueName, theme.series[0])]
    : [squareKey(valueName, theme.series[1]), squareKey(highlightName, theme.series[0])];
}

/** The track behind each column (a capacity, the places), drawn first and at the same place as its column. */
function track(theme: ChartTheme, name: string, data: number[]) {
  return {
    type: 'bar' as const, name, data, barMaxWidth: BAR_MAX, barGap: '-100%', z: 1,
    itemStyle: { color: theme.grid, borderRadius: columnTop() }
  };
}

/** The columns of values over their track, each in its own colour (`data` says it). */
function valueColumns<T>(theme: ChartTheme, name: string, data: T[]) {
  return { type: 'bar' as const, name, barMaxWidth: BAR_MAX, z: 2, itemStyle: { color: theme.series[0], borderRadius: columnTop() }, data };
}

/** The ranges that are ranges (lower below upper) as `[column, lower, upper]`, for the whiskers. */
function whiskerData(ranges: (Range | null)[] | undefined): number[][] {
  return (ranges ?? []).flatMap((range, index) => (range && range.lower < range.upper ? [[index, range.lower, range.upper]] : []));
}

/** "Mon 12, Tue 15 (likely 10 to 20)", or with a capacity "Mon 12 of 20". */
function columnSummary(title: string, categories: string[], values: number[], ranges?: (Range | null)[], capacity?: number[]): string {
  return `${title}: ${categories.map((category, index) => {
    const value = capacity ? outOf(values[index], capacity[index]) : `${values[index]}`;
    return `${category} ${value}${likelySuffix(ranges?.[index]?.lower, ranges?.[index]?.upper)}`;
  }).join(', ')}.`;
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
  const whiskers = whiskerData(ranges);
  const legend: LegendItem[] = [
    ...(capacity ? [squareKey(WORDS.capacity, theme.grid)] : []),
    ...markedLegend(theme, valueName, highlight, highlightName),
    ...(whiskers.length ? [{ name: WORDS.likelyRange, color: theme.text, mark: 'whisker' as const }] : [])
  ];
  const summary = columnSummary(title, categories, values, ranges, capacity);
  const colour = markedColour(theme, highlight);
  return {
    summary,
    ...(legend.length > 1 ? { legend } : {}),
    options: {
      ...base(theme, summary),
      xAxis: categoryAxis(theme, categories),
      yAxis: valueAxis(theme),
      series: [
        ...(capacity ? [track(theme, WORDS.capacity, capacity)] : []),
        {
          ...valueColumns(theme, valueName, values.map((value, index) => ({ value, itemStyle: { color: colour(index) } }))),
          // With whiskers over the columns, the value sits at the column's foot, clear of the whisker.
          label: whiskers.length ? valueLabel(theme, 'insideBottom', true) : valueLabel(theme, 'top')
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
  const shareText = (index: number) => `${share(index)} %`;
  const summary = `${title}: ${categories.map((category, index) =>
    `${category} ${outOf(booked[index], places[index])} (${full(index) ? WORDS.fullInSentence : shareText(index)})`).join(', ')}.`;
  const colour = markedColour(theme, highlight);
  return {
    summary,
    legend: [squareKey(WORDS.places, theme.grid), ...markedLegend(theme, valueName, highlight, highlightName)],
    options: {
      ...base(theme, summary),
      xAxis: categoryAxis(theme, categories),
      yAxis: percentAxis(theme),
      series: [
        { ...track(theme, WORDS.places, categories.map(() => 100)), silent: true, tooltip: { show: false } },
        valueColumns(theme, valueName, categories.map((_, index) => ({
          value: share(index),
          itemStyle: { color: colour(index) },
          label: { ...valueLabel(theme, 'top'), formatter: full(index) ? WORDS.full : shareText(index) }
        })))
      ]
    }
  };
}

/** " (over)" after a value above zero, " (under)" after one below, nothing after zero. */
function overOrUnder(value: number, overName: string, underName: string): string {
  if (value > 0) return ` (${overName.toLowerCase()})`;
  return value < 0 ? ` (${underName.toLowerCase()})` : '';
}

/** One diverging column: above zero the strong step rounded at its top, below the light one rounded at its foot. */
function divergingColumn(theme: ChartTheme, value: number) {
  const below = value < 0;
  return {
    value,
    itemStyle: {
      color: below ? theme.series[1] : theme.series[0],
      borderRadius: below ? [0, 0, MARK_RADIUS, MARK_RADIUS] : columnTop()
    },
    label: { ...valueLabel(theme, below ? 'bottom' : 'top'), formatter: signed(value) }
  };
}

/**
 * Days as columns above and below zero (D54's *Difference*: forecast minus ordered), the only diverging axis: above is
 * `overName` (the forecast said more), below `underName`, each in its own step, with the signed value at the free end.
 */
export function divergingColumns(config: {
  title: string; categories: string[]; values: number[]; theme: ChartTheme; overName: string; underName: string;
}): ChartSpec {
  const { title, categories, values, theme, overName, underName } = config;
  const summary = `${title}: ${categories.map((category, index) =>
    `${category} ${signed(values[index])}${overOrUnder(values[index], overName, underName)}`).join(', ')}.`;
  return {
    summary,
    legend: [squareKey(overName, theme.series[0]), squareKey(underName, theme.series[1])],
    options: {
      ...base(theme, summary),
      xAxis: categoryAxis(theme, categories),
      // Not from zero: the axis takes in the values below it too, and the category axis sits on zero.
      yAxis: { ...valueAxis(theme), min: undefined, axisLabel: { ...valueAxis(theme).axisLabel, formatter: minus } },
      series: [{
        type: 'bar' as const,
        name: title,
        barMaxWidth: BAR_MAX,
        data: values.map(value => divergingColumn(theme, value))
      }]
    }
  };
}
