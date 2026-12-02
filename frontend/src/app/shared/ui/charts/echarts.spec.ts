import { TestBed } from '@angular/core/testing';
import { chartTheme } from './chart-theme';
import {
  ChartSpec, barChart, columnChart, divergingColumns, fillColumns, groupedBars, lineChart, percentBars, pieChart, sparkline, stackedBar,
  withMotion
} from './chart-options';
import { CHART_FACTORY } from './echarts';

/**
 * Every option builder drawn by the real ECharts (SVG, in jsdom): a series or component a builder uses but echarts.ts
 * did not register would fail here, not in a browser. Specs elsewhere test the options; this one only that they draw.
 */
describe('CHART_FACTORY with ECharts', () => {
  const theme = chartTheme(() => '10 20 30');
  const specs: [string, ChartSpec][] = [
    ['a bar chart', barChart({ title: 'Left', theme, data: [{ label: 'Ciorbă', value: 3 }] })],
    ['a column chart with whiskers and a capacity', columnChart({
      title: 'Forecast', valueName: 'Portions', theme, categories: ['Mon', 'Tue'], values: [5, 7],
      ranges: [{ lower: 4, upper: 6 }, null], capacity: [10, 10], highlight: 0
    })],
    ['a stacked bar', stackedBar({ title: 'Status', theme, categories: ['Ciorbă'], series: [{ name: 'Picked up', values: [2], tone: 'ok' }] })],
    ['a line chart with a band', lineChart({
      title: 'Accuracy', theme, categories: ['1 Dec', '2 Dec'], series: [{ name: 'Ordered', values: [3, 4], tone: 'series-1', dashed: true }],
      band: { name: 'Likely range', lower: [2, 3], upper: [4, 5] }
    })],
    ['a sparkline', sparkline({ title: 'Trend', values: [1, 2, 3], theme })],
    ['a pie', pieChart({ title: 'Share', theme, parts: [{ label: 'Ciorbă', value: 3 }, { label: 'Sarmale', value: 0 }, { label: 'Papanași', value: 2, tone: 'ok' as const }] })],
    ['a donut with its total', pieChart({ title: 'Share', theme, donut: true, totalLabel: 'cooked', parts: [{ label: 'Ciorbă', value: 3 }, { label: 'Sarmale', value: 0 }, { label: 'Papanași', value: 2, tone: 'ok' as const }] })],
    ['bars side by side', groupedBars({ title: 'Dishes', theme, horizontal: true, categories: ['Ciorbă'], series: [{ name: 'Left', values: [2], tone: 'soldout' }] })],
    ['100 % bars', percentBars({ title: 'Dishes', theme, categories: ['Ciorbă'], series: [{ name: 'Left', values: [2], tone: 'soldout' }] })],
    ['fill columns', fillColumns({ title: 'Windows', valueName: 'Booked', theme, categories: ['12:00'], booked: [3], places: [4], highlight: 0 })],
    ['diverging columns', divergingColumns({ title: 'Difference', theme, categories: ['1 Dec', '2 Dec'], values: [2, -1], overName: 'Over', underName: 'Under' })]
  ];

  for (const [name, spec] of specs) {
    it(`given ${name}, when drawn, then ECharts draws it as SVG in the element`, () => {
      const element = document.createElement('div');
      Object.defineProperty(element, 'clientWidth', { value: 400 });
      Object.defineProperty(element, 'clientHeight', { value: 300 });
      document.body.append(element);
      const chart = TestBed.inject(CHART_FACTORY)(element);

      chart.setOption(withMotion(spec.options, false), { notMerge: true });

      expect(element.querySelector('svg')).not.toBeNull();
      chart.dispose();
      element.remove();
    });
  }
});

describe('the universal transition with ECharts', () => {
  it('given a stacked bar drawn, when the same numbers come as a donut, then ECharts morphs one into the other without an error', () => {
    const theme = chartTheme(() => '10 20 30');
    const element = document.createElement('div');
    Object.defineProperty(element, 'clientWidth', { value: 400 });
    Object.defineProperty(element, 'clientHeight', { value: 300 });
    document.body.append(element);
    const chart = TestBed.inject(CHART_FACTORY)(element);
    const series = [{ name: 'Picked up', values: [3], tone: 'ok' as const }, { name: 'Left', values: [1], tone: 'soldout' as const }];
    chart.setOption(withMotion(stackedBar({ title: 'Split', theme, categories: ['Today'], series }).options, false), { notMerge: true });

    const morph = () => chart.setOption(withMotion(pieChart({
      title: 'Split', theme, donut: true, parts: series.map(part => ({ label: part.name, value: part.values[0], tone: part.tone }))
    }).options, false), { notMerge: true });

    expect(morph).not.toThrow();
    expect(element.querySelector('svg')).not.toBeNull();
    chart.dispose();
    element.remove();
  });
});
