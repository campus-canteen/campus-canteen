import { formatNumber } from '@angular/common';
import { Component, LOCALE_ID, booleanAttribute, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { REDUCED_MOTION, counted } from '../motion';
import { formatRon } from '../ron.pipe';
import { ChartThemeStore } from './chart-theme';
import { ChartComponent } from './chart.component';
import { sparkline } from './chart-options';

/** The sparkline's name: the tile's label and that it is a trend. */
function trendTitle(label: string): string {
  return $localize`:@@kpi.trend:${label}:label:, trend`;
}

/** How a KPI's change reads: up is good (picked up), up is bad (no-shows), or neither (orders). */
export type DeltaSense = 'up-good' | 'up-bad' | 'neutral';

/**
 * A KPI tile (D51): a figure, not a card of a record. The label, the number in the display face (counting up when it
 * arrives, at once under reduced motion), an optional "of N", an optional change against a named point ("+3 since
 * 10:00"), signed so it reads without colour and coloured by whether that direction is good, and an optional
 * sparkline. Screen readers get the final number only, never the count. On a live page (`pulse`, Today) a number that
 * changes after it first showed pulses once, a ring that widens and fades from the tile (D51), never under reduced
 * motion. With `money` the figure is an amount in RON, written as every price is ("37,75 RON"): it counts up in whole
 * RON and ends on the exact amount, which is what a screen reader gets.
 */
@Component({
  selector: 'cc-kpi',
  imports: [ChartComponent],
  template: `
    <div class="flex h-full flex-col gap-1 rounded border border-rim bg-surface p-4" [class.animate-pulse-once]="pulsing()"
      [attr.data-pulse]="pulsing() ? '' : null" (animationend)="pulsing.set(false)">
      <p class="text-sm font-semibold text-fg-muted">{{ label() }}</p>
      <p class="flex flex-wrap items-baseline gap-x-2 font-display text-fg">
        <span class="text-4xl font-bold leading-none" aria-hidden="true" data-kpi-value>{{ figure(shown()) }}</span>
        <span class="sr-only">{{ figure(value()) }}</span>
        @if (of() !== null) { <span class="text-base font-semibold text-fg-muted" i18n="@@kpi.of">of {{ number(of()!) }}</span> }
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
  /** A live page's tile: a later change of `value` pulses once. */
  readonly pulse = input(false, { transform: booleanAttribute });
  /** The value is an amount in RON: two decimals and the unit, in the app's locale (`formatRon`), instead of a count. */
  readonly money = input(false, { transform: booleanAttribute });

  private readonly reduced = inject(REDUCED_MOTION);
  private readonly locale = inject(LOCALE_ID);
  private readonly themes = inject(ChartThemeStore);
  readonly shown = counted(() => this.value());
  readonly pulsing = signal(false);

  /** A tile's number in the app's locale, to one decimal at most ("6,3" in Romanian and French, "6.3" in English). */
  number(value: number): string {
    return formatNumber(value, this.locale, '1.0-1');
  }

  /** The tile's own figure: an amount in RON with `money` ("37,75 RON"), else a number as `number` writes it. */
  figure(value: number): string {
    return this.money() ? formatRon(value, this.locale) : this.number(value);
  }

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
    ? sparkline({ title: trendTitle(this.label()), values: this.trend(), theme: this.themes.theme() })
    : null));

  constructor() {
    let previous: number | null = null;
    effect(() => {
      const value = this.value();
      const changed = previous !== null && previous !== value;
      previous = value;
      if (changed && this.pulse() && !untracked(this.reduced)) this.pulsing.set(true);
    });
  }
}
