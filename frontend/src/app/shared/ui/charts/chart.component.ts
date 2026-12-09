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
 *
 * The legend (two series or more) is HTML above the plot, not ECharts': it wraps like any text on a phone and pushes
 * the plot down instead of covering it. Each key is drawn as its series is (a square for bars, a line or a dashed line,
 * a band, a whisker), so identity never rests on colour alone. The height is the plot's; the legend adds to it.
 */
@Component({
  selector: 'cc-chart',
  template: `
    @if (spec().legend; as legend) {
      <ul class="mb-2 flex flex-wrap gap-x-4 gap-y-1 text-sm text-fg" data-legend>
        @for (item of legend; track item.name) {
          <li class="flex items-center gap-2">
            @switch (item.mark) {
              @case ('square') { <span class="h-3 w-3 shrink-0 rounded-sm" [style.background-color]="item.color" aria-hidden="true"></span> }
              @case ('line') { <span class="h-0.5 w-4 shrink-0" [style.background-color]="item.color" aria-hidden="true"></span> }
              @case ('dashed') { <span class="w-4 shrink-0 border-t-2 border-dashed" [style.border-top-color]="item.color" aria-hidden="true"></span> }
              @case ('band') { <span class="h-3 w-4 shrink-0 opacity-25" [style.background-color]="item.color" aria-hidden="true"></span> }
              @case ('whisker') {
                <span class="flex h-3 w-3 shrink-0 flex-col items-center justify-between" aria-hidden="true">
                  <span class="h-0.5 w-full" [style.background-color]="item.color"></span>
                  <span class="w-0.5 flex-1" [style.background-color]="item.color"></span>
                  <span class="h-0.5 w-full" [style.background-color]="item.color"></span>
                </span>
              }
            }
            {{ item.name }}
          </li>
        }
      </ul>
    }
    <div #canvas class="w-full" role="img" [attr.aria-label]="spec().summary" [style.height]="shownHeight()"></div>
  `,
  host: { class: 'block w-full', '(document:keydown.escape)': 'hideTip()' }
})
export class ChartComponent {
  readonly spec = input.required<ChartSpec>();
  /** The plot's height when the spec gives none (a column or line chart); a legend adds its own lines above it. */
  readonly height = input('16rem');

  private readonly factory = inject(CHART_FACTORY);
  private readonly reduced = inject(REDUCED_MOTION);
  private readonly canvas = viewChild.required<ElementRef<HTMLElement>>('canvas');
  private readonly chart = signal<ChartHandle | null>(null);
  readonly shownHeight = computed(() => this.spec().height ?? this.height());

  /** The size the chart was last fitted to, so a resize happens only when the element's size really changed. */
  private fitted = { width: -1, height: -1 };
  /** Draws the settled options still to come after a spec's `enter` frame, once ECharts says its animations ended. */
  private settle: (() => void) | undefined;
  /** Whether the last spec drawn had an enter frame: a pie after a pie (Today's refresh, donut to pie) is drawn whole. */
  private hadEnter = false;

  constructor() {
    const destroyRef = inject(DestroyRef);
    afterNextRender(() => {
      const element = this.canvas().nativeElement;
      const chart = this.factory(element);
      this.fitted = { width: element.clientWidth, height: element.clientHeight };
      const observer = typeof ResizeObserver === 'undefined' ? null : new ResizeObserver(() => this.fit(chart, element));
      observer?.observe(element);
      destroyRef.onDestroy(() => {
        this.stopSettling(chart);
        observer?.disconnect();
        chart.dispose();
      });
      this.chart.set(chart);
    });
    effect(() => {
      const chart = this.chart();
      const spec = this.spec();
      const reduced = this.reduced();
      if (!chart) return;
      // A new form may be taller (a bar of 5 rem becomes an 18 rem donut): the chart takes the new height and is fitted
      // to it before the new options, so the morph (D54) runs at that size. A resize after the options redraws them
      // without the morph, so the ResizeObserver's own call, which follows, finds the size already fitted.
      const element = this.canvas().nativeElement;
      element.style.height = this.shownHeight();
      this.fit(chart, element);
      this.stopSettling(chart);
      element.removeAttribute('data-labels-in');
      // With motion, a spec's `enter` frame comes first (a pie without its labels) and the settled options, merged,
      // once ECharts has ended every animation of it; `data-labels-in` fades the labels in then (`styles.css`). Not
      // after a set time: a switch from bars to a pie ran past the 400 ms reveal, and the labels came before the ring
      // had closed (CH3's shots). Only when the pie first appears: one redrawn as a pie (Today's refresh every minute)
      // keeps its labels instead of hiding them and fading them back.
      if (spec.enter && !reduced && !this.hadEnter) {
        const settle = () => {
          this.stopSettling(chart);
          chart.setOption(withMotion(spec.options, false), { notMerge: false });
          element.setAttribute('data-labels-in', '');
        };
        this.settle = settle;
        chart.on('finished', settle);
        chart.setOption(withMotion(spec.enter, false), { notMerge: true });
      } else {
        chart.setOption(withMotion(spec.options, reduced), { notMerge: true });
      }
      this.hadEnter = !!spec.enter;
    });
  }

  /** Escape puts the tooltip away without moving the pointer (WCAG 1.4.13); the numbers stay in the page's text. */
  hideTip(): void {
    this.chart()?.dispatchAction({ type: 'hideTip' });
  }

  private stopSettling(chart: ChartHandle): void {
    if (!this.settle) return;
    chart.off('finished', this.settle);
    this.settle = undefined;
  }

  private fit(chart: ChartHandle, element: HTMLElement): void {
    const size = { width: element.clientWidth, height: element.clientHeight };
    if (size.width === this.fitted.width && size.height === this.fitted.height) return;
    this.fitted = size;
    chart.resize();
  }
}
