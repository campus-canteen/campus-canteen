import { Component, computed, input } from '@angular/core';
import { ForecastDay } from '../../core/models/api.models';
import { formatMenuDate } from '../../core/time/canteen-time';

/**
 * The forecast's days as bars (UC-10): the day's total portions, with its interval as a whisker when the forecaster
 * gives one (SSA; the baseline's is a point). One series, so no legend: the page's heading names it, each bar carries
 * its number, and the page lists the same values in a table. Built from HTML, not SVG, so the labels stay at their
 * real size at every width. Display only (R10).
 */
@Component({
  selector: 'cc-forecast-chart',
  template: `
    <div class="grid gap-2 border-b border-rim-strong sm:gap-4" [style.grid-template-columns]="'repeat(' + days().length + ', minmax(0, 1fr))'" aria-hidden="true">
      @for (day of days(); track day.date) {
        <div class="relative h-60" [title]="tooltip(day)">
          <div class="absolute inset-x-[28%] bottom-0 rounded-t-sm bg-fg-muted" [style.height.%]="share(day.portions)"></div>
          @if (day.lower < day.upper) {
            <div class="absolute left-1/2 w-3 -translate-x-1/2 border-y-2 border-fg" [style.bottom.%]="share(day.lower)" [style.height.%]="share(day.upper) - share(day.lower)">
              <div class="mx-auto h-full w-0.5 bg-fg"></div>
            </div>
          }
          <span class="absolute inset-x-0 text-center font-display text-base font-bold text-fg" [style.bottom]="'calc(' + share(top(day)) + '% + 6px)'">{{ day.portions }}</span>
        </div>
      }
    </div>
    <div class="mt-2 grid gap-2 sm:gap-4" [style.grid-template-columns]="'repeat(' + days().length + ', minmax(0, 1fr))'" aria-hidden="true">
      @for (day of days(); track day.date) { <span class="text-center font-display text-sm font-semibold text-fg">{{ format(day.date) }}</span> }
    </div>
  `,
  host: { class: 'block' }
})
export class ForecastChartComponent {
  readonly days = input.required<ForecastDay[]>();
  protected readonly format = formatMenuDate;
  /** The scale's top: the highest bar or whisker plus room for its label. */
  private readonly highest = computed(() => Math.max(1, ...this.days().map(day => this.top(day))) * 1.15);

  top(day: ForecastDay): number {
    return Math.max(day.portions, day.upper);
  }

  /** A value's height as a share of the plot, never thinner than a sliver so a zero still shows. */
  share(value: number): number {
    return Math.max(1, Math.round((value / this.highest()) * 1000) / 10);
  }

  tooltip(day: ForecastDay): string {
    const range = day.lower < day.upper ? `, likely ${day.lower} to ${day.upper}` : '';
    return `${formatMenuDate(day.date)}: about ${day.portions} portions${range}`;
  }
}
