import { BarDatum, ChartSpec, WORDS, base, named, percents, squareKey, toneColor } from './chart-base';
import { ChartTheme } from './chart-theme';
import type { ChartOptions } from './echarts';

/** The most slices a pie or a donut is drawn with (D54): past eight, a part is too thin to read and the palette ends. */
export const PIE_MAX = 8;

/** Whether parts can be a pie or a donut (D54): two parts at least, eight at most. */
export function fitsPie(parts: number): boolean {
  return parts >= 2 && parts <= PIE_MAX;
}

/** What a pie's frames are built from: the parts and each one's colour and share. */
interface PieParts {
  parts: BarDatum[];
  colour: (part: BarDatum, index: number) => string;
  shares: number[];
}

/**
 * The slices, from 12 o'clock clockwise: a zero part is not drawn. The gap between slices is the panel's own colour
 * (as the stacked bar's); slices stay square-edged. `shown` puts the shares and their leader lines in or leaves them out.
 */
function slices(theme: ChartTheme, title: string, donut: boolean, pie: PieParts, shown: boolean) {
  return {
    type: 'pie' as const,
    name: title,
    radius: donut ? ['44%', '64%'] : [0, '64%'],
    center: ['50%', '50%'],
    startAngle: 90,
    clockwise: true,
    avoidLabelOverlap: true,
    labelLayout: { hideOverlap: true },
    itemStyle: { borderColor: theme.surface, borderWidth: 2, borderRadius: 0 },
    emptyCircleStyle: { color: theme.grid },
    labelLine: { show: shown, length: 6, length2: 6, lineStyle: { color: theme.axis, width: 1 } },
    data: pie.parts.flatMap((part, index) => (part.value > 0 ? [{
      value: part.value,
      name: named(part),
      itemStyle: { color: pie.colour(part, index) },
      label: { show: shown, color: theme.text, fontFamily: theme.displayFont, fontSize: 14, fontWeight: 600 as const, formatter: `${pie.shares[index]} %` }
    }] : []))
  };
}

/** The donut's hole: an invisible pie at the centre whose label is the total over `totalLabel`, out of the tooltip. */
function donutTotal(theme: ChartTheme, total: number, totalLabel: string, shown: boolean) {
  return {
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
  };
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
  const pie: PieParts = {
    parts,
    shares: percents(parts.map(part => part.value)),
    colour: (part, index) => (part.tone ? toneColor(theme, part.tone) : theme.categorical[index])
  };
  const said = (part: BarDatum, index: number) => `${named(part)} ${part.value} (${pie.shares[index]} %)`;
  const summary = `${title}, ${total} ${totalLabel}: ${parts.map(said).join(', ')}.`;
  const options = base(theme, summary);
  // `shown` is false only for the `enter` frame: the shares, their leader lines and the total in the hole are left out
  // until the slices are in, then drawn, which ECharts fades in (it fades in a label it had not drawn, not a change of
  // opacity, CH3's shots).
  const build = (shown: boolean): ChartOptions => ({
    ...options,
    tooltip: { ...options.tooltip, trigger: 'item' },
    series: [slices(theme, title, donut, pie, shown), ...(donut ? [donutTotal(theme, total, totalLabel, shown)] : [])]
  });
  return {
    summary,
    height: '18rem',
    legend: parts.map((part, index) => squareKey(said(part, index), pie.colour(part, index))),
    options: build(true),
    enter: build(false)
  };
}
