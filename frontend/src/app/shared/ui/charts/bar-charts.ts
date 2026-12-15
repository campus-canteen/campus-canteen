import {
  BAR_MAX, BarDatum, ChartSpec, LegendItem, SeriesData, barEnd, base, categoryAxis, columnTop, named, percentAxis, percents,
  rowsHeight, squareKey, toneColor, valueAxis, valueLabel
} from './chart-base';
import { ChartTheme } from './chart-theme';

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
        itemStyle: { borderRadius: barEnd() },
        label: valueLabel(theme, 'right'),
        data: data.map(datum => ({ value: datum.value, itemStyle: { color: toneColor(theme, datum.tone ?? 'series-1') } }))
      }]
    }
  };
}

/** The legend of parts: one square key per series, in its tone. */
function partsLegend(theme: ChartTheme, series: SeriesData[]): LegendItem[] {
  return series.map(part => squareKey(part.name, toneColor(theme, part.tone)));
}

/** The parts of each named thing in words: "Ciorbă: picked up 3, left 2; Sarmale: …" (stacked and side by side). */
function partsSummary(title: string, categories: string[], series: SeriesData[]): string {
  return `${title}: ${categories.map((category, index) =>
    `${category}: ${series.map(part => `${part.name.toLowerCase()} ${part.values[index] ?? 0}`).join(', ')}`).join('; ')}.`;
}

/**
 * One part of a stacked bar. The 2 px gap between parts is the panel's own colour (dataviz: the surface gap, never a
 * drawn border). The parts stay square, where they meet each other and at the ends, so the bar reads as one whole and
 * no part as a pill.
 */
function stackedPart(theme: ChartTheme, part: SeriesData, data: (number | null)[]) {
  return {
    type: 'bar' as const,
    name: part.name,
    stack: 'total',
    barMaxWidth: BAR_MAX,
    itemStyle: { color: toneColor(theme, part.tone), borderColor: theme.surface, borderWidth: 2, borderRadius: 0 },
    data
  };
}

/** Each named thing (a dish) as one bar split into parts (picked up, no-show, to collect, left), with a legend. */
export function stackedBar(config: { title: string; categories: string[]; series: SeriesData[]; theme: ChartTheme }): ChartSpec {
  const { title, categories, series, theme } = config;
  const summary = partsSummary(title, categories, series);
  return {
    summary,
    height: rowsHeight(categories.length),
    legend: partsLegend(theme, series),
    options: {
      ...base(theme, summary),
      xAxis: valueAxis(theme),
      yAxis: categoryAxis(theme, categories, true),
      series: series.map(part => stackedPart(theme, part, part.values))
    }
  };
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
    itemStyle: { color: toneColor(theme, part.tone), borderRadius: horizontal ? barEnd() : columnTop() },
    ...(horizontal ? { label: valueLabel(theme, 'right') } : {}),
    data: part.values
  }));
  return {
    summary,
    ...(horizontal ? { height: `${Math.max(8, categories.length * (series.length + 1) * 0.9 + 3)}rem` } : {}),
    ...(series.length > 1 ? { legend: partsLegend(theme, series) } : {}),
    options: {
      ...base(theme, summary),
      ...(horizontal
        ? { xAxis: valueAxis(theme), yAxis: categoryAxis(theme, categories, true) }
        : { xAxis: categoryAxis(theme, categories), yAxis: valueAxis(theme) }),
      series: bars
    }
  };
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
    legend: partsLegend(theme, series),
    options: {
      ...base(theme, summary),
      xAxis: percentAxis(theme),
      yAxis: categoryAxis(theme, categories, true),
      series: series.map((part, which) => stackedPart(theme, part, categories.map((_, index) => shares[index][which])))
    }
  };
}
