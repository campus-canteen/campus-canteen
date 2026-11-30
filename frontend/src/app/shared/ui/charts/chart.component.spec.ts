import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { REDUCED_MOTION } from '../motion';
import { ChartSpec } from './chart-options';
import { ChartComponent } from './chart.component';
import { CHART_FACTORY, ChartHandle, ChartOptions } from './echarts';

/** A chart that records what it was asked to do, in place of ECharts (specs test the options, not the drawing). */
class FakeChart implements ChartHandle {
  readonly options: ChartOptions[] = [];
  disposed = false;
  setOption(options: ChartOptions): void {
    this.options.push(options);
  }
  resize(): void {}
  dispose(): void {
    this.disposed = true;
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
    expect(charts[0].chart.options[0]['series']).toEqual([{ type: 'bar', data: [1] }]);
  });

  it('given a spec, when rendered, then its summary is the chart\'s accessible name', async () => {
    fixture.detectChanges();
    await fixture.whenStable();

    expect(charts[0].element.getAttribute('aria-label')).toBe('Portions: Ciorbă 12.');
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
});
