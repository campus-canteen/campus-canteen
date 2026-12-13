import { ChartTheme, chartTheme } from './chart-theme';
import {
  BAR_MAX, PIE_MAX, barChart, columnChart, divergingColumns, fillColumns, fitsPie, groupedBars, lineChart, percentBars, percents, pieChart,
  rowsHeight, signed, sparkline, stackedBar, toneColor, withMotion
} from './chart-options';

/** A theme whose every token is a different, recognisable colour, so a spec can tell which token a mark took. */
const TOKENS: Record<string, string> = {
  fg: '1 1 1', 'fg-muted': '2 2 2', surface: '3 3 3', sunken: '4 4 4', 'chart-grid': '5 5 5', 'rim-strong': '6 6 6',
  'chart-1': '7 7 7', 'chart-2': '8 8 8', soup: '9 9 9', main: '10 10 10', side: '11 11 11', dessert: '12 12 12',
  ok: '13 13 13', danger: '14 14 14', soldout: '15 15 15', closed: '16 16 16',
  ...Object.fromEntries([1, 2, 3, 4, 5, 6, 7, 8].map(slot => [`chart-cat-${slot}`, `${20 + slot} ${20 + slot} ${20 + slot}`]))
};
const theme: ChartTheme = chartTheme(name => TOKENS[name] ?? '');

// The builders return ECharts' option union; a spec reads it as plain data, any depth, so its values are `any`.
// eslint-disable-next-line @typescript-eslint/no-explicit-any -- a spec's view of ECharts' options as plain data
type Loose = Record<string, any>;
const series = (options: object): Loose[] => (options as Loose)['series'];

describe('toneColor', () => {
  const cases: [Parameters<typeof toneColor>[1], string][] = [
    ['series-1', 'rgb(7, 7, 7)'], ['series-2', 'rgb(8, 8, 8)'], ['reference', 'rgb(6, 6, 6)'], ['soup', 'rgb(9, 9, 9)'],
    ['dessert', 'rgb(12, 12, 12)'], ['ok', 'rgb(13, 13, 13)'], ['danger', 'rgb(14, 14, 14)'], ['soldout', 'rgb(15, 15, 15)'],
    ['closed', 'rgb(16, 16, 16)']
  ];
  for (const [tone, colour] of cases) {
    it(`given the ${tone} tone, when coloured, then it takes its token`, () => {
      const result = toneColor(theme, tone);

      expect(result).toBe(colour);
    });
  }
});

describe('withMotion', () => {
  it('given reduced motion, when applied, then ECharts does not animate', () => {
    const options = withMotion({ series: [] }, true);

    expect(options['animation']).toBe(false);
  });

  it('given no reduced motion, when applied, then ECharts animates', () => {
    const options = withMotion({ series: [] }, false);

    expect(options['animation']).toBe(true);
  });
});

describe('rowsHeight', () => {
  it('given few rows, when sized, then the chart is at least 8 rem tall', () => {
    const height = rowsHeight(1);

    expect(height).toBe('8rem');
  });

  it('given many rows, when sized, then each row gets 2.5 rem plus the axis (a legend adds its own lines above the plot)', () => {
    const height = rowsHeight(10);

    expect(height).toBe('28rem');
  });
});

describe('barChart', () => {
  const spec = barChart({
    title: 'Portions left per dish',
    theme,
    data: [{ label: 'Ciorbă', value: 12, tone: 'soup' }, { label: 'Sarmale', value: 0, tone: 'soldout', note: 'sold out' }, { label: 'Plain', value: 3 }]
  });

  it('given dishes, when built, then the summary says every value in words, a state included', () => {
    const summary = spec.summary;

    expect(summary).toBe('Portions left per dish: Ciorbă 12, Sarmale (sold out) 0, Plain 3.');
  });

  it('given dishes, when built, then the bars are horizontal, first on top, and the state is in the label too', () => {
    const options = spec.options as Loose;

    expect(options['yAxis'].type).toBe('category');
    expect(options['yAxis'].inverse).toBe(true);
    expect(options['yAxis'].data).toEqual(['Ciorbă', 'Sarmale (sold out)', 'Plain']);
    expect(options['xAxis'].min).toBe(0);
    expect(options['yAxis'].axisLabel.overflow).toBe('break');
  });

  it('given dishes, when built, then each bar takes its tone, plain bars the first step, and bars are at most 24 px thick', () => {
    const [bars] = series(spec.options);

    expect(bars['data'].map((datum: Loose) => datum['itemStyle'].color)).toEqual(['rgb(9, 9, 9)', 'rgb(15, 15, 15)', 'rgb(7, 7, 7)']);
    expect(bars['data'].map((datum: Loose) => datum['value'])).toEqual([12, 0, 3]);
    expect(bars['barMaxWidth']).toBe(BAR_MAX);
  });

  it('given bars, when built, then only the free end is rounded, by 2 px, and the end at the baseline is square', () => {
    const [bars] = series(spec.options);

    expect(bars['itemStyle'].borderRadius).toEqual([0, 2, 2, 0]);
  });

  it('given one series, when built, then there is no legend, labels are in the text colour and ECharts reads the summary', () => {
    const options = spec.options as Loose;

    expect(spec.legend).toBeUndefined();
    expect(options['legend']).toBeUndefined();
    expect(series(options)[0]['label'].color).toBe('rgb(1, 1, 1)');
    expect(options['aria'].label.description).toBe(spec.summary);
    expect(spec.height).toBe('10.5rem');
  });
});

describe('columnChart', () => {
  it('given days with ranges, when built, then whiskers cover the days with a range and the summary names them', () => {
    const spec = columnChart({
      title: 'Forecast', valueName: 'Portions', theme, categories: ['Mon 7 Dec', 'Tue 8 Dec'], values: [120, 90],
      ranges: [{ lower: 100, upper: 140 }, { lower: 90, upper: 90 }]
    });

    const [columns, whiskers] = series(spec.options);
    expect(spec.summary).toBe('Forecast: Mon 7 Dec 120 (likely 100 to 140), Tue 8 Dec 90.');
    expect(columns['data'].map((datum: Loose) => datum['value'])).toEqual([120, 90]);
    expect(whiskers['type']).toBe('custom');
    expect(whiskers['data']).toEqual([[0, 100, 140]]);
    expect(columns['label'].position).toBe('insideBottom');
    expect(spec.legend).toEqual([
      { name: 'Portions', color: 'rgb(7, 7, 7)', mark: 'square' }, { name: 'Likely range', color: 'rgb(1, 1, 1)', mark: 'whisker' }
    ]);
    expect((spec.options as Loose)['legend']).toBeUndefined();
  });

  it('given a capacity, when built, then it is the track behind each column and the summary says booked of capacity', () => {
    const spec = columnChart({ title: 'Windows', valueName: 'Booked', theme, categories: ['12:00', '12:15'], values: [18, 4], capacity: [20, 20] });

    const [track, booked] = series(spec.options);
    expect(spec.summary).toBe('Windows: 12:00 18 of 20, 12:15 4 of 20.');
    expect(track['name']).toBe('Capacity');
    expect(track['data']).toEqual([20, 20]);
    expect(track['barGap']).toBe('-100%');
    expect(track['itemStyle'].color).toBe('rgb(5, 5, 5)');
    expect(track['itemStyle'].borderRadius).toEqual([2, 2, 0, 0]);
    expect(booked['name']).toBe('Booked');
    expect(booked['itemStyle'].borderRadius).toEqual([2, 2, 0, 0]);
    expect(spec.legend).toEqual([
      { name: 'Capacity', color: 'rgb(5, 5, 5)', mark: 'square' }, { name: 'Booked', color: 'rgb(7, 7, 7)', mark: 'square' }
    ]);
  });

  it('given a highlighted column, when built, then it takes the strong step, the others the light one, and the legend names both', () => {
    const spec = columnChart({ title: 'Windows', valueName: 'Booked', theme, categories: ['12:00', '12:15', '12:30'], values: [1, 2, 3], highlight: 1 });

    const [columns] = series(spec.options);
    expect(columns['data'].map((datum: Loose) => datum['itemStyle'].color)).toEqual(['rgb(8, 8, 8)', 'rgb(7, 7, 7)', 'rgb(8, 8, 8)']);
    expect(spec.legend).toEqual([
      { name: 'Booked', color: 'rgb(8, 8, 8)', mark: 'square' }, { name: 'Now', color: 'rgb(7, 7, 7)', mark: 'square' }
    ]);
  });

  it('given one plain series, when built, then there is no legend', () => {
    const spec = columnChart({ title: 'Days', valueName: 'Portions', theme, categories: ['Mon'], values: [3] });

    expect(spec.legend).toBeUndefined();
  });
});

describe('stackedBar', () => {
  const spec = stackedBar({
    title: 'Portions by status',
    theme,
    categories: ['Ciorbă', 'Sarmale'],
    series: [{ name: 'Picked up', values: [10, 4], tone: 'ok' }, { name: 'No-show', values: [1, null], tone: 'danger' }]
  });

  it('given parts, when built, then every part is stacked on one bar per dish with its state colour', () => {
    const parts = series(spec.options);

    expect(parts.map(part => part['stack'])).toEqual(['total', 'total']);
    expect(parts.map(part => part['itemStyle'].color)).toEqual(['rgb(13, 13, 13)', 'rgb(14, 14, 14)']);
  });

  it('given parts, when built, then the parts are parted by a 2 px gap in the panel colour and stay square, with a legend', () => {
    const parts = series(spec.options);

    expect(parts[0]['itemStyle'].borderColor).toBe('rgb(3, 3, 3)');
    expect(parts[0]['itemStyle'].borderWidth).toBe(2);
    expect(parts[0]['itemStyle'].borderRadius).toBe(0);
    expect(spec.legend).toEqual([
      { name: 'Picked up', color: 'rgb(13, 13, 13)', mark: 'square' }, { name: 'No-show', color: 'rgb(14, 14, 14)', mark: 'square' }
    ]);
  });

  it('given parts, when built, then the summary gives every dish its parts, a missing value as 0', () => {
    const summary = spec.summary;

    expect(summary).toBe('Portions by status: Ciorbă: picked up 10, no-show 1; Sarmale: picked up 4, no-show 0.');
  });
});

describe('lineChart', () => {
  const spec = lineChart({
    title: 'Accuracy',
    theme,
    categories: ['1 Dec', '2 Dec'],
    series: [{ name: 'Ordered', values: [100, 110], tone: 'series-1' }, { name: 'Baseline', values: [95, null], tone: 'reference', dashed: true }],
    band: { name: 'Likely range', lower: [90, 100], upper: [120, 130] }
  });

  it('given a band, when built, then the summary says each day\'s likely range after its values, and none where the band is no range', () => {
    const narrow = lineChart({ title: 'Forecast', theme, categories: ['1 Dec', '2 Dec'], series: [{ name: 'Portions', values: [100, 110], tone: 'series-1' }],
      band: { name: 'Likely range', lower: [90, 110], upper: [120, 110] } });

    expect(spec.summary).toBe('Accuracy: 1 Dec: ordered 100, baseline 95 (likely 90 to 120); 2 Dec: ordered 110, baseline none (likely 100 to 130).');
    expect(narrow.summary).toBe('Forecast: 1 Dec: portions 100 (likely 90 to 120); 2 Dec: portions 110.');
  });

  it('given a band, when built, then it is a stacked wash from the lower to the upper bound, out of the tooltip', () => {
    const [low, band] = series(spec.options);

    expect(low['data']).toEqual([90, 100]);
    expect(band['data']).toEqual([30, 30]);
    expect(band['areaStyle'].color).toBe('rgb(7, 7, 7)');
    expect(band['tooltip'].show).toBe(false);
  });

  it('given lines, when built, then the value axis starts near the data instead of at zero, unlike bars', () => {
    const axis = (spec.options as Loose)['yAxis'];

    expect(axis.scale).toBe(true);
    expect(axis.min).toBeUndefined();
  });

  it('given lines, when built, then they are 2 px, a reference is dashed, and dots carry a ring in the panel colour', () => {
    const [, , ordered, baseline] = series(spec.options);

    expect(ordered['lineStyle'].width).toBe(2);
    expect(ordered['lineStyle'].type).toBe('solid');
    expect(baseline['lineStyle'].type).toBe('dashed');
    expect(baseline['lineStyle'].color).toBe('rgb(6, 6, 6)');
    expect(ordered['itemStyle'].borderColor).toBe('rgb(3, 3, 3)');
  });

  it('given lines and a band, when built, then the legend names the lines (a reference dashed) and the band only', () => {
    const legend = spec.legend;

    expect(legend).toEqual([
      { name: 'Ordered', color: 'rgb(7, 7, 7)', mark: 'line' }, { name: 'Baseline', color: 'rgb(6, 6, 6)', mark: 'dashed' },
      { name: 'Likely range', color: 'rgb(7, 7, 7)', mark: 'band' }
    ]);
  });

  it('given a missing value, when built, then the summary says none for it', () => {
    const summary = spec.summary;

    expect(summary).toBe('Accuracy: 1 Dec: ordered 100, baseline 95 (likely 90 to 120); 2 Dec: ordered 110, baseline none (likely 100 to 130).');
  });
});

describe('sparkline', () => {
  it('given values, when built, then there are no axes or tooltip, and only the last point is marked in the strong step', () => {
    const spec = sparkline({ title: 'Orders, trend', values: [3, 5, 8], theme });

    const options = spec.options as Loose;
    const [line] = series(options);
    expect(options['xAxis'].show).toBe(false);
    expect(options['yAxis'].show).toBe(false);
    expect(options['tooltip'].show).toBe(false);
    expect(line['lineStyle'].color).toBe('rgb(2, 2, 2)');
    expect(line['data'].slice(0, 2)).toEqual([3, 5]);
    expect(line['data'][2].itemStyle.color).toBe('rgb(7, 7, 7)');
    expect(spec.summary).toBe('Orders, trend: 3, 5, 8.');
  });
});

describe('withMotion and the morph', () => {
  it('given motion, when applied, then every series takes part in the universal transition (D54)', () => {
    const options = withMotion({ series: [{ type: 'bar', data: [1] }, { type: 'pie', data: [] }] }, false);

    expect(series(options).map(item => item['universalTransition'])).toEqual([
      { enabled: true, divideShape: 'clone' }, { enabled: true, divideShape: 'clone' }
    ]);
  });

  it('given options without series, when applied, then none are added', () => {
    const options = withMotion({ aria: { enabled: true } }, false);

    expect(options['series']).toBeUndefined();
    expect(options['animation']).toBe(true);
  });

  it('given reduced motion, when applied, then no series morphs', () => {
    const options = withMotion({ series: [{ type: 'bar', data: [1] }] }, true);

    expect(series(options)[0]['universalTransition'].enabled).toBe(false);
  });
});

describe('percents', () => {
  const cases: [number[], number[]][] = [
    [[1, 1, 1], [34, 33, 33]], [[88, 25, 6, 34], [58, 16, 4, 22]], [[0, 5], [0, 100]], [[0, 0], [0, 0]]
  ];
  for (const [values, expected] of cases) {
    it(`given ${values.join(', ')}, when shared out, then the whole percents are ${expected.join(', ')} and add up to 100 or all are 0`, () => {
      const result = percents(values);

      expect(result).toEqual(expected);
    });
  }
});

describe('fitsPie', () => {
  const cases: [number, boolean][] = [[1, false], [2, true], [8, true], [9, false]];
  for (const [parts, fits] of cases) {
    it(`given ${parts} parts, when asked, then a pie ${fits ? 'fits' : 'does not fit'}`, () => {
      const result = fitsPie(parts);

      expect(result).toBe(fits);
    });
  }
});

describe('pieChart', () => {
  const split = [
    { label: 'Picked up', value: 6, tone: 'ok' as const }, { label: 'To collect', value: 0, tone: 'series-1' as const },
    { label: 'No-show', value: 1, tone: 'danger' as const }, { label: 'Left', value: 3, tone: 'soldout' as const }
  ];
  const pie = pieChart({ title: 'Portions cooked today', parts: split, theme });
  const donut = pieChart({ title: 'Portions cooked today', parts: split, theme, donut: true, totalLabel: 'cooked' });

  it('given a split, when built, then the summary says the total and every part with its share, a zero part included', () => {
    const summary = donut.summary;

    expect(summary).toBe('Portions cooked today, 10 cooked: Picked up 6 (60 %), To collect 0 (0 %), No-show 1 (10 %), Left 3 (30 %).');
  });

  it('given no total label, when built, then the summary says "in all"', () => {
    const summary = pie.summary;

    expect(summary).toBe('Portions cooked today, 10 in all: Picked up 6 (60 %), To collect 0 (0 %), No-show 1 (10 %), Left 3 (30 %).');
  });

  it('given a zero part, when built, then it is not drawn, and the drawn slices keep the order given, from 12 o\'clock clockwise', () => {
    const [slices] = series(pie.options);

    expect(slices['data'].map((slice: Loose) => slice['name'])).toEqual(['Picked up', 'No-show', 'Left']);
    expect(slices['startAngle']).toBe(90);
    expect(slices['clockwise']).toBe(true);
  });

  it('given a split, when built, then each slice wears its state colour, is cut from the next by a 2 px gap in the panel colour, and says its share', () => {
    const [slices] = series(pie.options);

    expect(slices['data'].map((slice: Loose) => slice['itemStyle'].color)).toEqual(['rgb(13, 13, 13)', 'rgb(14, 14, 14)', 'rgb(15, 15, 15)']);
    expect(slices['itemStyle']).toEqual({ borderColor: 'rgb(3, 3, 3)', borderWidth: 2, borderRadius: 0 });
    expect(slices['data'].map((slice: Loose) => slice['label'].formatter)).toEqual(['60 %', '10 %', '30 %']);
    expect(slices['data'][0]['label'].color).toBe('rgb(1, 1, 1)');
  });

  it('given a split, when built, then the legend names every part with its value and share, the zero part included', () => {
    const legend = pie.legend;

    expect(legend).toEqual([
      { name: 'Picked up 6 (60 %)', color: 'rgb(13, 13, 13)', mark: 'square' }, { name: 'To collect 0 (0 %)', color: 'rgb(7, 7, 7)', mark: 'square' },
      { name: 'No-show 1 (10 %)', color: 'rgb(14, 14, 14)', mark: 'square' }, { name: 'Left 3 (30 %)', color: 'rgb(15, 15, 15)', mark: 'square' }
    ]);
  });

  it('given a pie, when built, then it is a whole disc with no hole and an item tooltip', () => {
    const options = pie.options as Loose;

    expect(series(options).length).toBe(1);
    expect(series(options)[0]['radius'][0]).toBe(0);
    expect(options['tooltip'].trigger).toBe('item');
  });

  it('given a donut, when built, then it is a ring whose hole says the total and its label, out of the tooltip', () => {
    const [ring, hole] = series(donut.options);

    expect(ring['radius']).toEqual(['44%', '64%']);
    expect(hole['label'].formatter).toBe('{total|10}\n{label|cooked}');
    expect(hole['label'].position).toBe('center');
    expect(hole['silent']).toBe(true);
    expect(hole['tooltip'].show).toBe(false);
  });

  it('given parts without a tone (dishes), when built, then they take the categorical palette by their place in the list', () => {
    const spec = pieChart({ title: 'Share', theme, parts: [{ label: 'Ciorbă', value: 2 }, { label: 'Sarmale', value: 1 }, { label: 'Papanași', value: 1 }] });

    const [slices] = series(spec.options);
    expect(slices['data'].map((slice: Loose) => slice['itemStyle'].color)).toEqual(['rgb(21, 21, 21)', 'rgb(22, 22, 22)', 'rgb(23, 23, 23)']);
  });

  it('given nothing at all, when built, then nothing is drawn and the empty ring is the grid colour', () => {
    const spec = pieChart({ title: 'Share', theme, parts: [{ label: 'Ciorbă', value: 0 }, { label: 'Sarmale', value: 0 }] });

    const [slices] = series(spec.options);
    expect(slices['data']).toEqual([]);
    expect(slices['emptyCircleStyle'].color).toBe('rgb(5, 5, 5)');
    expect(spec.summary).toBe('Share, 0 in all: Ciorbă 0 (0 %), Sarmale 0 (0 %).');
  });

  it('given more than eight parts, when built, then it refuses, since a page must not offer the form', () => {
    const parts = Array.from({ length: PIE_MAX + 1 }, (_, index) => ({ label: `Dish ${index}`, value: 1 }));

    const build = () => pieChart({ title: 'Share', theme, parts });

    expect(build).toThrow(RangeError);
  });

  it('given a donut, when built, then its enter frame is the same chart without the shares, their lines and the total, and the settled one draws them', () => {
    const [ring, hole] = series(donut.enter!);
    const [settledRing, settledHole] = series(donut.options);

    expect(ring['data'].map((slice: Loose) => slice['label'].show)).toEqual([false, false, false]);
    expect(ring['labelLine'].show).toBe(false);
    expect(hole['label'].show).toBe(false);
    expect(settledRing['data'].map((slice: Loose) => slice['label'].show)).toEqual([true, true, true]);
    expect(settledRing['labelLine'].show).toBe(true);
    expect(settledHole['label'].show).toBe(true);
    expect(ring['data'].map((slice: Loose) => slice['value'])).toEqual(settledRing['data'].map((slice: Loose) => slice['value']));
  });
});

describe('groupedBars', () => {
  const parts = [{ name: 'Picked up', values: [3, 1], tone: 'ok' as const }, { name: 'Left', values: [2, null], tone: 'soldout' as const }];

  it('given dishes, when built horizontally, then each part is its own bar from the baseline, first dish on top, with its value at the tip', () => {
    const spec = groupedBars({ title: 'Portions per dish', categories: ['Ciorbă', 'Sarmale'], series: parts, theme, horizontal: true });

    const options = spec.options as Loose;
    const [picked, left] = series(options);
    expect(options['yAxis'].type).toBe('category');
    expect(options['yAxis'].inverse).toBe(true);
    expect(picked['stack']).toBeUndefined();
    expect(picked['itemStyle']).toEqual({ color: 'rgb(13, 13, 13)', borderRadius: [0, 2, 2, 0] });
    expect(left['label'].position).toBe('right');
    expect(spec.height).toBe('8.4rem');
  });

  it('given many dishes, when built horizontally, then the plot grows with the bars', () => {
    const spec = groupedBars({ title: 'P', categories: ['A', 'B', 'C', 'D', 'E'], series: parts, theme, horizontal: true });

    const height = spec.height;

    expect(height).toBe(`${5 * 3 * 0.9 + 3}rem`);
  });

  it('given days, when built as columns, then they stand on the category axis, rounded at the top, unlabelled, at the default height', () => {
    const spec = groupedBars({ title: 'Portions per day', categories: ['1 Dec', '2 Dec'], series: parts, theme });

    const options = spec.options as Loose;
    expect(options['xAxis'].type).toBe('category');
    expect(options['yAxis'].min).toBe(0);
    expect(series(options)[0]['itemStyle'].borderRadius).toEqual([2, 2, 0, 0]);
    expect(series(options)[0]['label']).toBeUndefined();
    expect(spec.height).toBeUndefined();
  });

  it('given parts, when built, then the summary says each thing\'s parts, a missing one as 0, and the legend names them', () => {
    const spec = groupedBars({ title: 'Portions per dish', categories: ['Ciorbă', 'Sarmale'], series: parts, theme });

    expect(spec.summary).toBe('Portions per dish: Ciorbă: picked up 3, left 2; Sarmale: picked up 1, left 0.');
    expect(spec.legend!.map(item => item.name)).toEqual(['Picked up', 'Left']);
  });

  it('given one series, when built, then there is no legend', () => {
    const spec = groupedBars({ title: 'P', categories: ['A'], series: [parts[0]], theme });

    const legend = spec.legend;

    expect(legend).toBeUndefined();
  });
});

describe('percentBars', () => {
  const spec = percentBars({
    title: 'Portions per dish', theme, categories: ['Ciorbă', 'Sarmale'],
    series: [{ name: 'Picked up', values: [3, 0], tone: 'ok' }, { name: 'Left', values: [1, null], tone: 'soldout' }]
  });

  it('given dishes, when built, then each bar is its own whole: the parts are whole percents of it, stacked, up to 100 %', () => {
    const options = spec.options as Loose;

    expect(series(options).map(part => part['data'])).toEqual([[75, 0], [25, 0]]);
    expect(series(options)[0]['stack']).toBe('total');
    expect(options['xAxis'].max).toBe(100);
    expect(options['xAxis'].axisLabel.formatter).toBe('{value} %');
  });

  it('given dishes, when built, then the summary keeps the counts and adds the shares', () => {
    const summary = spec.summary;

    expect(summary).toBe('Portions per dish: Ciorbă: picked up 3 (75 %), left 1 (25 %); Sarmale: picked up 0 (0 %), left 0 (0 %).');
  });

  it('given dishes, when built, then the parts are square and cut by the panel colour, with a legend', () => {
    const [picked] = series(spec.options);

    expect(picked['itemStyle']).toEqual({ color: 'rgb(13, 13, 13)', borderColor: 'rgb(3, 3, 3)', borderWidth: 2, borderRadius: 0 });
    expect(spec.legend!.map(item => item.name)).toEqual(['Picked up', 'Left']);
  });
});

describe('fillColumns', () => {
  const spec = fillColumns({
    title: 'Orders per pickup window', valueName: 'Booked', theme, categories: ['12:00', '12:15', '12:30'],
    booked: [5, 10, 0], places: [10, 10, 0], highlight: 1
  });

  it('given windows, when built, then each column is its booked share of its places, with the share or Full above it', () => {
    const [, booked] = series(spec.options);

    expect(booked['data'].map((datum: Loose) => datum['value'])).toEqual([50, 100, 0]);
    expect(booked['data'].map((datum: Loose) => datum['label'].formatter)).toEqual(['50 %', 'Full', '0 %']);
  });

  it('given windows, when built, then the summary says booked of places and the share, or full', () => {
    const summary = spec.summary;

    expect(summary).toBe('Orders per pickup window: 12:00 5 of 10 (50 %), 12:15 10 of 10 (full), 12:30 0 of 0 (0 %).');
  });

  it('given windows, when built, then a full-height track stands behind each column, out of the tooltip, on a 0 to 100 % axis', () => {
    const options = spec.options as Loose;
    const [track] = series(options);

    expect(track['data']).toEqual([100, 100, 100]);
    expect(track['itemStyle'].color).toBe('rgb(5, 5, 5)');
    expect(track['tooltip'].show).toBe(false);
    expect(options['yAxis'].max).toBe(100);
  });

  it('given the window now, when built, then it is the strong step and the rest the light one, as the legend says', () => {
    const [, booked] = series(spec.options);

    expect(booked['data'].map((datum: Loose) => datum['itemStyle'].color)).toEqual(['rgb(8, 8, 8)', 'rgb(7, 7, 7)', 'rgb(8, 8, 8)']);
    expect(spec.legend).toEqual([
      { name: 'Places', color: 'rgb(5, 5, 5)', mark: 'square' }, { name: 'Booked', color: 'rgb(8, 8, 8)', mark: 'square' },
      { name: 'Now', color: 'rgb(7, 7, 7)', mark: 'square' }
    ]);
  });

  it('given no window marked, when built, then every column is the strong step and the legend has no Now', () => {
    const plain = fillColumns({ title: 'W', valueName: 'Booked', theme, categories: ['12:00'], booked: [12], places: [10] });

    const [, booked] = series(plain.options);
    expect(booked['data'][0]['itemStyle'].color).toBe('rgb(7, 7, 7)');
    expect(booked['data'][0]['value']).toBe(100);
    expect(plain.legend!.map(item => item.name)).toEqual(['Places', 'Booked']);
  });
});

describe('signed', () => {
  const cases: [number, string][] = [[3, '+3'], [-2, '−2'], [0, '0']];
  for (const [value, words] of cases) {
    it(`given ${value}, when written, then it reads ${words}`, () => {
      const result = signed(value);

      expect(result).toBe(words);
    });
  }
});

describe('divergingColumns', () => {
  const spec = divergingColumns({
    title: 'Forecast minus ordered', theme, categories: ['1 Dec', '2 Dec', '3 Dec'], values: [4, -2, 0], overName: 'Over', underName: 'Under'
  });

  it('given differences, when built, then the summary says each signed, with over or under', () => {
    const summary = spec.summary;

    expect(summary).toBe('Forecast minus ordered: 1 Dec +4 (over), 2 Dec −2 (under), 3 Dec 0.');
  });

  it('given differences, when built, then over is the strong step rounded at its top, under the light one rounded at its foot, each with its signed value', () => {
    const [columns] = series(spec.options);

    const [over, under] = columns['data'];
    expect(over['itemStyle']).toEqual({ color: 'rgb(7, 7, 7)', borderRadius: [2, 2, 0, 0] });
    expect(under['itemStyle']).toEqual({ color: 'rgb(8, 8, 8)', borderRadius: [0, 0, 2, 2] });
    expect(over['label'].position).toBe('top');
    expect(under['label'].position).toBe('bottom');
    expect(under['label'].formatter).toBe('−2');
  });

  it('given differences, when built, then the value axis is not held at zero and writes a minus sign below it', () => {
    const axis = (spec.options as Loose)['yAxis'];

    expect(axis.min).toBeUndefined();
    expect(axis.axisLabel.formatter(-4)).toBe('−4');
    expect(axis.axisLabel.formatter(4)).toBe('4');
  });

  it('given differences, when built, then the legend says over and under', () => {
    const legend = spec.legend;

    expect(legend).toEqual([{ name: 'Over', color: 'rgb(7, 7, 7)', mark: 'square' }, { name: 'Under', color: 'rgb(8, 8, 8)', mark: 'square' }]);
  });
});
