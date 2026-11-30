import { Component, DestroyRef, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { MOTION, REDUCED_MOTION, animationFrames, countUp } from '../motion';
import { ChartThemeStore } from './chart-theme';
import { ChartComponent } from './chart.component';
import { sparkline } from './chart-options';

/** How a KPI's change reads: up is good (picked up), up is bad (no-shows), or neither (orders). */
export type DeltaSense = 'up-good' | 'up-bad' | 'neutral';

/**
 * A KPI tile (D51): a figure, not a card of a record. The label, the number in the display face (counting up when it
 * arrives, at once under reduced motion), an optional "of N", an optional change against a named point ("+3 since
 * 10:00"), signed so it reads without colour and coloured by whether that direction is good, and an optional
 * sparkline. Screen readers get the final number only, never the count.
 */
@Component({
  selector: 'cc-kpi',
  imports: [ChartComponent],
  template: `
    <div class="flex h-full flex-col gap-1 rounded-lg border border-rim bg-surface p-4">
      <p class="text-sm font-semibold text-fg-muted">{{ label() }}</p>
      <p class="flex flex-wrap items-baseline gap-x-2 font-display text-fg">
        <span class="text-4xl font-bold leading-none" aria-hidden="true" data-kpi-value>{{ shown() }}</span>
        <span class="sr-only">{{ value() }}</span>
        @if (of() !== null) { <span class="text-base font-semibold text-fg-muted">of {{ of() }}</span> }
      </p>
      @if (delta() !== null) {
        <p class="font-display text-sm font-semibold" [class]="deltaClass()">{{ deltaText() }}</p>
      }
      @if (sparkSpec(); as spec) {
        <cc-chart class="mt-auto" [spec]="spec" height="2.5rem" />
      }
    </div>
  `,
  host: { class: 'block h-full' }
})
export class KpiComponent {
  readonly label = input.required<string>();
  readonly value = input.required<number>();
  readonly of = input<number | null>(null);
  readonly delta = input<number | null>(null);
  /** What the change is measured against, in words ("since the last refresh", "on last Tuesday"). */
  readonly deltaLabel = input('');
  readonly sense = input<DeltaSense>('neutral');
  readonly trend = input<number[]>([]);

  private readonly reduced = inject(REDUCED_MOTION);
  private readonly themes = inject(ChartThemeStore);
  readonly shown = signal(0);

  readonly deltaText = computed(() => {
    const delta = this.delta() ?? 0;
    const sign = delta > 0 ? '+' : delta < 0 ? '−' : '±';
    return `${sign}${Math.abs(delta)} ${this.deltaLabel()}`.trim();
  });
  readonly deltaClass = computed(() => {
    const delta = this.delta() ?? 0;
    const sense = this.sense();
    if (delta === 0 || sense === 'neutral') return 'text-fg-muted';
    return (delta > 0) === (sense === 'up-good') ? 'text-ok' : 'text-danger';
  });
  readonly sparkSpec = computed(() => (this.trend().length > 1
    ? sparkline({ title: `${this.label()}, trend`, values: this.trend(), theme: this.themes.theme() })
    : null));

  constructor() {
    let stop = () => {};
    inject(DestroyRef).onDestroy(() => stop());
    effect(() => {
      const target = this.value();
      const reduced = this.reduced();
      stop();
      if (reduced) {
        this.shown.set(target);
        return;
      }
      stop = countUp(untracked(this.shown), target, MOTION.count, value => this.shown.set(value), animationFrames);
    });
  }
}
