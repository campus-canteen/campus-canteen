import { ChartTheme, chartTheme } from './chart-theme';
import { BAR_MAX, barChart, columnChart, lineChart, rowsHeight, sparkline, stackedBar, toneColor, withMotion } from './chart-options';

/** A theme whose every token is a different, recognisable colour, so a spec can tell which token a mark took. */
const TOKENS: Record<string, string> = {
  fg: '1 1 1', 'fg-muted': '2 2 2', surface: '3 3 3', sunken: '4 4 4', 'chart-grid': '5 5 5', 'rim-strong': '6 6 6',
  'chart-1': '7 7 7', 'chart-2': '8 8 8', soup: '9 9 9', main: '10 10 10', side: '11 11 11', dessert: '12 12 12',
  ok: '13 13 13', danger: '14 14 14', soldout: '15 15 15', closed: '16 16 16'
};
const theme: ChartTheme = chartTheme(name => TOKENS[name] ?? '');

// The builders return ECharts' option union; a spec reads it as plain data.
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

    expect(summary).toBe('Accuracy: 1 Dec: ordered 100, baseline 95; 2 Dec: ordered 110, baseline none.');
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
