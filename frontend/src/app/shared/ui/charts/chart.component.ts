import { Component, DestroyRef, ElementRef, afterNextRender, computed, effect, inject, input, signal, viewChild } from '@angular/core';
import { REDUCED_MOTION } from '../motion';
import { ChartSpec, withMotion } from './chart-options';
import { CHART_FACTORY, ChartHandle } from './echarts';

/**
 * Our one chart wrapper (D51, no ngx-echarts): draws a `ChartSpec` from the option builders with ECharts as SVG. It
 * creates the chart after the first render, redraws whenever the spec changes (a page builds it in a `computed` from
 * its data and `ChartThemeStore.theme()`, so a theme switch redraws too), follows its own size with a ResizeObserver,
 * animates only without reduced motion, and disposes the chart with the component. Works zoneless: everything it
 * reads is a signal. Its accessible name is the spec's summary, the same numbers in words; the page also shows them as
 * text (a table or a sentence beside the chart).
 */
@Component({
  selector: 'cc-chart',
  template: `<div #canvas class="h-full w-full" role="img" [attr.aria-label]="spec().summary"></div>`,
  host: { class: 'block w-full', '[style.height]': 'shownHeight()' }
})
export class ChartComponent {
  readonly spec = input.required<ChartSpec>();
  /** The height when the spec gives none (a column or line chart). */
  readonly height = input('16rem');

  private readonly factory = inject(CHART_FACTORY);
  private readonly reduced = inject(REDUCED_MOTION);
  private readonly canvas = viewChild.required<ElementRef<HTMLElement>>('canvas');
  private readonly chart = signal<ChartHandle | null>(null);
  readonly shownHeight = computed(() => this.spec().height ?? this.height());

  constructor() {
    const destroyRef = inject(DestroyRef);
    afterNextRender(() => {
      const element = this.canvas().nativeElement;
      const chart = this.factory(element);
      const observer = typeof ResizeObserver === 'undefined' ? null : new ResizeObserver(() => chart.resize());
      observer?.observe(element);
      destroyRef.onDestroy(() => {
        observer?.disconnect();
        chart.dispose();
      });
      this.chart.set(chart);
    });
    effect(() => {
      const chart = this.chart();
      const options = withMotion(this.spec().options, this.reduced());
      chart?.setOption(options, { notMerge: true });
    });
  }
}
