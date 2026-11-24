import { Component, computed, inject, signal } from '@angular/core';
import { ForecastApiService } from '../../core/api/forecast-api.service';
import { problemMessage } from '../../core/api/api-error';
import { DemandForecast } from '../../core/models/api.models';
import { formatMenuDate } from '../../core/time/canteen-time';
import { ForecastChartComponent } from './forecast-chart.component';

export const MODE_LABELS: Readonly<Record<DemandForecast['mode'], string>> = {
  ml: 'SSA model (ML.NET)',
  baseline: 'Baseline: the same weekday last week',
  fake: 'Test forecaster'
};

/**
 * The AI module's answer for the kitchen (UC-10, README §10): the total portions for each of the next 5 working days,
 * as bars and as a table, with which forecaster answered and the history it read. A suggestion only: it never fills in
 * a form or changes stock (R10); the manager sets the portions in Menus.
 */
@Component({
  selector: 'cc-forecast-page',
  imports: [ForecastChartComponent],
  template: `
    <main class="mx-auto max-w-[1100px] px-4 py-6 md:px-8 md:py-10 xl:px-12">
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl">Forecast</h1>
      <p class="mt-3 max-w-[65ch] text-base text-fg-muted">Portions the whole canteen is likely to sell on each of the next working days, from past orders. A suggestion for planning: the portions you publish are always yours to set.</p>

      @if (error()) {
        <p role="alert" class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</p>
      } @else if (forecast(); as result) {
        <section aria-labelledby="chart-heading" class="mt-8 rounded-lg border border-rim bg-surface p-4 md:p-6">
          <h2 id="chart-heading" class="font-display text-2xl font-bold text-fg">Portions per day, next {{ result.days.length }} working days</h2>
          <cc-forecast-chart class="mt-6" [days]="result.days" />
          <table class="mt-8 w-full border-collapse text-left">
            <caption class="sr-only">Forecast portions per working day</caption>
            <thead><tr class="border-b border-rim-strong text-sm text-fg-muted">
              <th scope="col" class="py-2 pr-4 font-semibold">Day</th>
              <th scope="col" class="py-2 pr-4 text-right font-semibold">Portions</th>
              <th scope="col" class="py-2 text-right font-semibold">Likely range</th>
            </tr></thead>
            <tbody>
              @for (day of result.days; track day.date) {
                <tr class="border-b border-rim last:border-b-0">
                  <th scope="row" class="py-2 pr-4 font-display font-semibold text-fg">{{ format(day.date) }}</th>
                  <td class="py-2 pr-4 text-right font-display text-fg">{{ day.portions }}</td>
                  <td class="py-2 text-right font-display text-fg-muted">{{ day.lower < day.upper ? day.lower + ' to ' + day.upper : 'No range' }}</td>
                </tr>
              }
            </tbody>
          </table>
        </section>
        <dl class="mt-6 grid gap-x-8 gap-y-3 text-sm sm:grid-cols-2">
          <div><dt class="text-fg-muted">Forecaster</dt><dd class="mt-0.5 font-semibold text-fg">{{ modeLabel() }}</dd></div>
          <div><dt class="text-fg-muted">History read</dt><dd class="mt-0.5 text-fg"><span class="font-display">{{ result.historyDays }}</span> working days, {{ format(result.historyFrom) }} to {{ format(result.historyTo) }}</dd></div>
        </dl>
        <p class="mt-4 max-w-[65ch] text-sm text-fg">{{ result.note }}</p>
      } @else {
        <p class="mt-8 text-sm text-fg-muted">Loading the forecast.</p>
      }
    </main>
  `
})
export class ForecastPageComponent {
  readonly forecast = signal<DemandForecast | null>(null);
  readonly error = signal('');
  readonly modeLabel = computed(() => {
    const result = this.forecast();
    return result ? MODE_LABELS[result.mode] : '';
  });
  protected readonly format = formatMenuDate;

  constructor() {
    inject(ForecastApiService).getForecast().subscribe({
      next: forecast => this.forecast.set(forecast),
      error: (error: unknown) => this.error.set(problemMessage(error, 'The forecast could not be loaded.'))
    });
  }
}
