import { Component, computed, input } from '@angular/core';
import { DemandForecast, IsoDate } from '../../core/models/api.models';
import { formatMenuDate } from '../../core/time/canteen-time';

const MODE_LABELS: Record<DemandForecast['mode'], string> = {
  ml: 'SSA model (ML.NET)',
  baseline: 'Baseline: the same weekday last week',
  fake: 'Test forecaster'
};

/**
 * The AI module's answer for the kitchen (UC-10, README §10): total portions for each of the next working days, which
 * forecaster answered and the history it read. Display only: it never fills in a form or changes stock (R10). The
 * publisher page loads the forecast and passes it in; the row of the menu date being built is highlighted.
 */
@Component({
  selector: 'cc-demand-forecast',
  template: `
    <section class="rounded-2xl bg-white p-7 shadow-card">
      <p class="text-xs font-bold uppercase tracking-[.16em] text-brand">Demand forecast</p>
      <h2 class="mt-2 text-2xl font-extrabold text-ink">Portions for the next working days</h2>
      @if (error()) {
        <p class="mt-5 rounded-xl bg-red-50 p-4 text-sm font-semibold text-red-700">{{ error() }}</p>
      } @else if (forecast(); as result) {
        <p class="mt-1 text-sm text-muted">{{ modeLabel() }} · from {{ result.historyDays }} working days of history ({{ format(result.historyFrom) }} to {{ format(result.historyTo) }})</p>
        <div class="mt-6 overflow-hidden rounded-xl border border-slate-100">
          <table class="w-full text-left text-sm">
            <thead class="bg-canvas text-xs uppercase tracking-wider text-muted"><tr><th class="px-4 py-3">Day</th><th class="px-4 py-3">Portions</th><th class="px-4 py-3">Likely range</th></tr></thead>
            <tbody class="divide-y divide-slate-100">
              @for (day of result.days; track day.date) {
                <tr [class]="day.date === selectedDate() ? 'bg-orange-50' : ''">
                  <td class="px-4 py-3 font-bold text-ink">{{ format(day.date) }}@if (day.date === selectedDate()) { <span class="ml-2 rounded-full bg-brand px-2 py-0.5 text-xs text-white">menu date</span>}</td>
                  <td class="px-4 py-3 font-extrabold text-ink">{{ day.portions }}</td>
                  <td class="px-4 py-3 text-muted">{{ day.lower === day.upper ? '–' : day.lower + ' to ' + day.upper }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        <p class="mt-4 text-xs text-muted">{{ result.note }}</p>
      } @else {
        <p class="mt-5 text-sm text-muted">Loading the forecast...</p>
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
  protected readonly format = formatMenuDate;
}
