import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { REDUCED_MOTION } from '../motion';
import { ChartSpec } from './chart-options';
import { ChartComponent } from './chart.component';
import { CHART_FACTORY, ChartHandle, ChartOptions } from './echarts';

/** A chart that records what it was asked to do, in place of ECharts (specs test the options, not the drawing). */
class FakeChart implements ChartHandle {
  readonly options: ChartOptions[] = [];
  /** Each draw's `notMerge`, in the same order as `options`. */
  readonly replaced: (boolean | undefined)[] = [];
  /** What it was asked, in order: `resize` and `draw`. */
  readonly calls: string[] = [];
  disposed = false;
  setOption(options: ChartOptions, settings?: { notMerge?: boolean }): void {
    this.options.push(options);
    this.replaced.push(settings?.notMerge);
    this.calls.push('draw');
  }
  resize(): void {
    this.calls.push('resize');
  }
  dispose(): void {
    this.disposed = true;
  }
  /** The actions it was sent (`hideTip`). */
  readonly actions: string[] = [];
  dispatchAction(action: { type: string }): void {
    this.actions.push(action.type);
  }
  /** Who listens for `finished` now. */
  readonly listeners = new Set<() => void>();
  on(_event: 'finished', handler: () => void): void {
    this.listeners.add(handler);
  }
  off(_event: 'finished', handler: () => void): void {
    this.listeners.delete(handler);
  }
  /** ECharts saying every animation of the last draw has ended. */
  finish(): void {
    for (const handler of [...this.listeners]) handler();
  }
}

describe('ChartComponent', () => {
  let fixture: ComponentFixture<ChartComponent>;
  let charts: { element: HTMLElement; chart: FakeChart }[];
  const reduced = signal(true);
  const spec = (summary: string, height?: string): ChartSpec => ({ summary, height, options: { series: [{ type: 'bar', data: [1] }] } });

  beforeEach(() => {
    charts = [];
    reduced.set(true);
    TestBed.configureTestingModule({
      providers: [
        { provide: REDUCED_MOTION, useValue: reduced },
        { provide: CHART_FACTORY, useValue: (element: HTMLElement) => { const chart = new FakeChart(); charts.push({ element, chart }); return chart; } }
      ]
    });
    fixture = TestBed.createComponent(ChartComponent);
    fixture.componentRef.setInput('spec', spec('Portions: Ciorbă 12.'));
  });

  it('given a spec, when rendered, then one chart is created in its element and drawn with the spec, replacing any earlier one', async () => {
    fixture.detectChanges();
    await fixture.whenStable();

    expect(charts.length).toBe(1);
    expect(charts[0].element.getAttribute('role')).toBe('img');
    expect(charts[0].chart.options.length).toBe(1);
    expect(charts[0].chart.options[0]['series']).toEqual([{ type: 'bar', data: [1], universalTransition: { enabled: false, divideShape: 'clone' } }]);
  });

  it('given a spec, when rendered, then its summary is the chart\'s accessible name', async () => {
    fixture.detectChanges();
    await fixture.whenStable();

    expect(charts[0].element.getAttribute('aria-label')).toBe('Portions: Ciorbă 12.');
  });

  it('given a drawn chart, when Escape is pressed, then its tooltip is put away', async () => {
    fixture.detectChanges();
    await fixture.whenStable();

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));

    expect(charts[0].chart.actions).toEqual(['hideTip']);
  });

  it('given reduced motion, when drawn, then ECharts does not animate', async () => {
    fixture.detectChanges();
    await fixture.whenStable();

    expect(charts[0].chart.options[0]['animation']).toBe(false);
  });

  it('given no reduced motion, when drawn, then ECharts animates', async () => {
    reduced.set(false);

    fixture.detectChanges();
    await fixture.whenStable();

    expect(charts[0].chart.options[0]['animation']).toBe(true);
  });

  it('given a drawn chart, when the spec changes, then the same chart is drawn again with the new spec', async () => {
    fixture.detectChanges();
    await fixture.whenStable();

    fixture.componentRef.setInput('spec', spec('Portions: Ciorbă 11.'));
    fixture.detectChanges();
    await fixture.whenStable();

    expect(charts.length).toBe(1);
    expect(charts[0].chart.options.length).toBe(2);
    expect(charts[0].element.getAttribute('aria-label')).toBe('Portions: Ciorbă 11.');
  });

  it('given a spec with a height, when rendered, then the plot takes it, else its own default', async () => {
    fixture.detectChanges();
    const plot = () => fixture.nativeElement.querySelector('[role="img"]') as HTMLElement;
    const fallback = plot().style.height;

    fixture.componentRef.setInput('spec', spec('Rows.', '12rem'));
    fixture.detectChanges();

    expect(fallback).toBe('16rem');
    expect(plot().style.height).toBe('12rem');
  });

  describe('fitted to its height', () => {
    // jsdom lays nothing out: an element is as tall as its style says (1 rem = 16 px) and 400 px wide.
    beforeEach(() => {
      vi.spyOn(HTMLElement.prototype, 'clientHeight', 'get').mockImplementation(function (this: HTMLElement) {
        return (parseFloat(this.style.height) || 0) * 16;
      });
      vi.spyOn(HTMLElement.prototype, 'clientWidth', 'get').mockReturnValue(400);
    });

    afterEach(() => vi.restoreAllMocks());

    it('given a drawn chart, when a taller form comes, then the plot takes the new height and is fitted to it before it is drawn', async () => {
      fixture.detectChanges();
      await fixture.whenStable();

      fixture.componentRef.setInput('spec', spec('Donut.', '18rem'));
      fixture.detectChanges();
      await fixture.whenStable();

      expect(charts[0].chart.calls).toEqual(['draw', 'resize', 'draw']);
      expect(charts[0].element.style.height).toBe('18rem');
    });

    it('given a drawn chart, when a form of the same height comes, then it is drawn without a resize, so its morph runs', async () => {
      fixture.detectChanges();
      await fixture.whenStable();

      fixture.componentRef.setInput('spec', spec('Columns.'));
      fixture.detectChanges();
      await fixture.whenStable();

      expect(charts[0].chart.calls).toEqual(['draw', 'draw']);
    });
  });

  it('given one series, when rendered, then no legend is drawn', () => {
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-legend]')).toBeNull();
  });

  it('given a legend, when rendered, then it is a list of the series by name above the plot, each key in its series colour', () => {
    fixture.componentRef.setInput('spec', {
      ...spec('Lines.'),
      legend: [{ name: 'Ordered', color: 'rgb(7, 7, 7)', mark: 'line' }, { name: 'Baseline', color: 'rgb(6, 6, 6)', mark: 'dashed' },
        { name: 'Likely range', color: 'rgb(7, 7, 7)', mark: 'band' }, { name: 'Range', color: 'rgb(1, 1, 1)', mark: 'whisker' },
        { name: 'Capacity', color: 'rgb(5, 5, 5)', mark: 'square' }]
    });

    fixture.detectChanges();

    const legend: HTMLElement = fixture.nativeElement.querySelector('[data-legend]');
    const items = Array.from(legend.querySelectorAll('li'));
    expect(items.map(item => item.textContent!.trim())).toEqual(['Ordered', 'Baseline', 'Likely range', 'Range', 'Capacity']);
    expect((items[0].querySelector('span') as HTMLElement).style.backgroundColor).toBe('rgb(7, 7, 7)');
    expect((items[1].querySelector('span') as HTMLElement).style.borderTopColor).toBe('rgb(6, 6, 6)');
    expect(items[3].querySelectorAll('span span').length).toBe(3);
    expect(legend.nextElementSibling!.getAttribute('role')).toBe('img');
  });

  it('given a drawn chart, when the component is destroyed, then the chart is disposed', async () => {
    fixture.detectChanges();
    await fixture.whenStable();

    fixture.destroy();

    expect(charts[0].chart.disposed).toBe(true);
  });

  describe('a spec with an enter frame (a pie\'s labels fading in, D54, CH3)', () => {
    const withEnter = (summary: string): ChartSpec => ({ ...spec(summary), enter: { series: [{ type: 'bar', data: [0] }] } });
    const drawnData = (chart: FakeChart) => chart.options.map(options => (options['series'] as { data: number[] }[])[0].data[0]);
    const draw = async () => {
      fixture.detectChanges();
      await fixture.whenStable();
      return charts[0].chart;
    };

    beforeEach(() => fixture.componentRef.setInput('spec', withEnter('Shares.')));

    it('given motion, when drawn, then the enter frame is drawn alone and the settled options wait for ECharts to end its animations', async () => {
      reduced.set(false);

      const chart = await draw();

      expect(drawnData(chart)).toEqual([0]);
      expect(chart.listeners.size).toBe(1);
    });

    it('given motion, when ECharts has ended the enter frame\'s animations, then the settled options are merged into it, once', async () => {
      reduced.set(false);
      const chart = await draw();

      chart.finish();
      chart.finish();

      expect(drawnData(chart)).toEqual([0, 1]);
      expect(chart.replaced).toEqual([true, false]);
      expect(chart.listeners.size).toBe(0);
    });

    it('given motion, when the labels are drawn, then the plot is marked so they fade in, and the next draw clears the mark', async () => {
      reduced.set(false);
      const chart = await draw();
      const plot = charts[0].element;
      const before = plot.hasAttribute('data-labels-in');

      chart.finish();
      const marked = plot.hasAttribute('data-labels-in');
      fixture.componentRef.setInput('spec', { summary: 'Bars.', options: { series: [{ type: 'bar', data: [7] }] } });
      fixture.detectChanges();
      await fixture.whenStable();

      expect(before).toBe(false);
      expect(marked).toBe(true);
      expect(plot.hasAttribute('data-labels-in')).toBe(false);
    });

    it('given motion, when the spec changes before the labels settled, then the earlier settle never draws', async () => {
      reduced.set(false);
      const chart = await draw();

      fixture.componentRef.setInput('spec', { summary: 'Bars.', options: { series: [{ type: 'bar', data: [7] }] } });
      fixture.detectChanges();
      await fixture.whenStable();
      chart.finish();

      expect(drawnData(chart)).toEqual([0, 7]);
      expect(chart.listeners.size).toBe(0);
    });

    it('given a pie drawn and settled with motion, when another spec with an enter frame comes (a refresh, donut to pie), then it is drawn whole, with nothing waiting', async () => {
      reduced.set(false);
      const chart = await draw();
      chart.finish();

      fixture.componentRef.setInput('spec', { ...spec('Shares again.'), options: { series: [{ type: 'bar', data: [2] }] }, enter: { series: [{ type: 'bar', data: [0] }] } });
      fixture.detectChanges();
      await fixture.whenStable();

      expect(drawnData(chart)).toEqual([0, 1, 2]);
      expect(chart.replaced).toEqual([true, false, true]);
      expect(chart.listeners.size).toBe(0);
    });

    it('given a pie, then bars, with motion, when a pie comes back, then it enters again without its labels', async () => {
      reduced.set(false);
      const chart = await draw();
      chart.finish();

      fixture.componentRef.setInput('spec', { summary: 'Bars.', options: { series: [{ type: 'bar', data: [7] }] } });
      fixture.detectChanges();
      await fixture.whenStable();
      fixture.componentRef.setInput('spec', withEnter('Shares again.'));
      fixture.detectChanges();
      await fixture.whenStable();

      expect(drawnData(chart)).toEqual([0, 1, 7, 0]);
      expect(chart.listeners.size).toBe(1);
    });

    it('given reduced motion, when drawn, then only the settled options are drawn, with nothing waiting', async () => {
      const chart = await draw();

      expect(drawnData(chart)).toEqual([1]);
      expect(chart.listeners.size).toBe(0);
    });

    it('given motion, when the component is destroyed before the labels settled, then it stops waiting', async () => {
      reduced.set(false);
      const chart = await draw();

      fixture.destroy();

      expect(chart.listeners.size).toBe(0);
    });
  });
});
