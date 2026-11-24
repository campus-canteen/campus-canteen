import { Component, computed, input } from '@angular/core';
import { DailyReport } from '../../core/models/api.models';
import { formatMenuDate } from '../../core/time/canteen-time';
import { WindowLoadComponent } from './window-load.component';

/**
 * One day's report (UC-17) as the Reports page shows it: the day's totals, then per dish the portions cooked, left,
 * ordered, to collect, picked up, not collected and turned away sold out (R19, D47), then the orders per pickup window.
 * The dishes are a table from 1024 px (eight columns fit) and a card per dish below it. Dishes by name (the API promises no order).
 */
const UNNAMED = 'Unnamed dish';

@Component({
  selector: 'cc-day-report',
  imports: [WindowLoadComponent],
  template: `
    <h2 class="font-display text-2xl font-bold text-fg">{{ format(report().date) }}</h2>
    <dl class="mt-4 grid grid-cols-2 overflow-hidden rounded-lg border border-rim bg-surface sm:grid-cols-3 lg:grid-cols-6 lg:divide-x lg:divide-rim">
      @for (total of totals(); track total.label) {
        <div class="border-b border-rim p-4 lg:border-b-0"><dt class="text-sm text-fg-muted">{{ total.label }}</dt><dd class="mt-1 font-display text-2xl font-bold text-fg">{{ total.value }}</dd></div>
      }
    </dl>

    <h3 class="mt-8 font-display text-lg font-bold text-fg">Dishes</h3>
    <table class="mt-3 block w-full lg:table lg:border-collapse">
      <caption class="sr-only">Portions per dish on {{ format(report().date) }}</caption>
      <thead class="hidden lg:table-header-group">
        <tr class="border-b border-rim-strong text-left text-sm text-fg-muted">
          <th scope="col" class="py-2 pr-6 font-semibold">Dish</th>
          @for (column of columns; track column.label) { <th scope="col" class="whitespace-nowrap py-2 pl-4 text-right font-semibold">{{ column.label }}</th> }
        </tr>
      </thead>
      <tbody class="grid gap-3 sm:grid-cols-2 lg:table-row-group">
        @for (dish of dishes(); track dish.menuItemId) {
          <tr class="block rounded border border-rim bg-surface p-4 lg:table-row lg:rounded-none lg:border-0 lg:border-b lg:bg-transparent lg:p-0">
            <th scope="row" class="block text-left font-semibold text-fg lg:table-cell lg:py-3 lg:pr-6">{{ dish.name || unnamed }}</th>
            @for (column of columns; track column.label) {
              <td class="mt-1 flex justify-between gap-4 font-display text-base text-fg lg:mt-0 lg:table-cell lg:py-3 lg:pl-4 lg:text-right">
                <span class="font-sans text-sm text-fg-muted lg:hidden">{{ column.label }}</span>{{ dish[column.key] }}
              </td>
            }
          </tr>
        } @empty {
          <tr class="block"><td class="block py-3 text-sm text-fg-muted">This menu has no dishes.</td></tr>
        }
      </tbody>
    </table>

    <h3 class="mt-8 font-display text-lg font-bold text-fg">Pickup windows</h3>
    <ol class="mt-3 max-w-xl rounded-lg border border-rim bg-surface">
      @for (window of report().slots; track window.start) {
        <li class="border-b border-rim px-4 py-2 last:border-b-0"><cc-window-load [start]="window.start" [end]="window.end" [booked]="window.booked" [capacity]="window.capacity" /></li>
      } @empty {
        <li class="p-4 text-sm text-fg-muted">This menu has no pickup windows.</li>
      }
    </ol>
  `,
  host: { class: 'block' }
})
export class DayReportComponent {
  readonly report = input.required<DailyReport>();
  protected readonly format = formatMenuDate;
  protected readonly unnamed = UNNAMED;
  protected readonly columns = [
    { key: 'portionsTotal', label: 'Cooked' },
    { key: 'portionsLeft', label: 'Left' },
    { key: 'portionsOrdered', label: 'Ordered' },
    { key: 'toCollect', label: 'To collect' },
    { key: 'pickedUp', label: 'Picked up' },
    { key: 'noShow', label: 'No-show' },
    { key: 'turnedAway', label: 'Turned away' }
  ] as const;

  readonly dishes = computed(() => [...this.report().dishes].sort((a, b) => (a.name || UNNAMED).localeCompare(b.name || UNNAMED)));
  readonly totals = computed(() => {
    const report = this.report();
    return [
      { label: 'Cooked', value: report.portionsTotal },
      { label: 'Ordered', value: report.portionsOrdered },
      { label: 'To collect', value: report.toCollect },
      { label: 'Picked up', value: report.pickedUp },
      { label: 'No-show', value: report.noShow },
      { label: 'Turned away', value: report.turnedAway }
    ];
  });
}
