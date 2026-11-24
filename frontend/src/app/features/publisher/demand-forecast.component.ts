import { Component, computed, input } from '@angular/core';
import { DemandForecast, IsoDate } from '../../core/models/api.models';
import { formatMenuDate } from '../../core/time/canteen-time';

const MODE_LABELS: Record<DemandForecast['mode'], string> = {
  ml: 'SSA model (ML.NET)',
  baseline: 'Baseline: the same weekday last week',
  fake: 'Test forecaster'
};

/**
 * The AI module's answer for the kitchen (UC-10, README §10), shown inside the publish panel: the day's total portions
 * for each of the next working days as five bars, the menu date being built marked, which forecaster answered and the
 * history it read. Display only: it never fills in a form or changes stock (R10). The publisher page loads the
 * forecast and passes it in.
 */
@Component({
  selector: 'cc-demand-forecast',
  template: `
    <section aria-labelledby="forecast-title">
      <div class="flex items-baseline justify-between gap-3">
        <h3 id="forecast-title" class="font-display text-lg font-bold text-fg">Forecast for the next working days</h3>
        @if (forecast()) { <p class="text-sm text-fg-muted">Portions for the whole day</p> }
      </div>
      @if (error()) {
        <p class="mt-3 rounded border border-danger/40 bg-danger-soft p-3 text-sm font-semibold text-danger">{{ error() }}</p>
      } @else if (forecast(); as result) {
        <ul class="mt-4 grid grid-cols-5 items-end gap-2">
          @for (day of result.days; track day.date) {
            <li class="flex flex-col items-center text-center" [attr.aria-current]="day.date === selectedDate() ? 'date' : null">
              <span class="font-display text-base font-bold text-fg">{{ day.portions }}</span>
              @if (day.lower < day.upper) { <span class="font-display text-sm text-fg-muted">{{ day.lower }} to {{ day.upper }}</span> }
              <svg viewBox="0 0 40 80" aria-hidden="true" class="mt-1 h-20 w-full">
                <rect x="4" [attr.y]="80 - barHeight(day.portions)" width="32" [attr.height]="barHeight(day.portions)" rx="2"
                  [class]="day.date === selectedDate() ? 'fill-action' : 'fill-rim-strong'" />
              </svg>
              <span class="mt-1 whitespace-nowrap font-display text-sm font-semibold text-fg">{{ format(day.date) }}</span>
              @if (day.date === selectedDate()) { <span class="mt-1 rounded bg-action px-2 text-sm font-semibold text-on-action">menu date</span> }
            </li>
          }
        </ul>
        <p class="mt-3 text-sm leading-5 text-fg-muted">{{ modeLabel() }}, from {{ result.historyDays }} working days of history ({{ format(result.historyFrom) }} to {{ format(result.historyTo) }}). {{ result.note }}</p>
      } @else {
        <p class="mt-3 text-sm text-fg-muted">Loading the forecast...</p>
      }
    </section>
  `
})
export class DemandForecastComponent {
  readonly forecast = input<DemandForecast | null>(null);
  readonly error = input('');
  readonly selectedDate = input<IsoDate>('');
  readonly modeLabel = computed(() => {
    const result = this.forecast();
    return result ? MODE_LABELS[result.mode] : '';
  });
  private readonly highest = computed(() => Math.max(1, ...(this.forecast()?.days.map(day => day.portions) ?? [1])));
  protected readonly format = formatMenuDate;

  /** The bar's height in the 80-unit drawing: proportional to the busiest day, never thinner than a sliver. */
  barHeight(portions: number): number {
    return Math.max(4, Math.round((portions / this.highest()) * 76));
  }
}
