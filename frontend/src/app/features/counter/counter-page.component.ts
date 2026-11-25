import { Component, computed, inject, signal } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Observable, catchError, forkJoin, of, throwError } from 'rxjs';
import { DailyMenusApiService } from '../../core/api/daily-menus-api.service';
import { OrdersApiService } from '../../core/api/orders-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { DailyMenu, DayOrder } from '../../core/models/api.models';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { formatMenuDate } from '../../core/time/canteen-time';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { IconComponent } from '../../shared/icon.component';
import { CounterWindow, STATUS_LABEL, counterWindows, matchesStudent } from './counter';

/**
 * The counter (README §8.5, UC-06, UC-07, UC-19): today's orders by pickup window, the window being served first, to
 * hand each one out or mark it a no-show. Today and the time come from the API (D31); the search filters in the
 * browser, since the API sends the whole day. *No-show* shows once a window has ended by the API's clock, a hint only:
 * the API decides (R6, R7) and its refusal is shown. After every action the list is read again, so two counters see
 * each other's work on their next refresh.
 */
@Component({
  selector: 'cc-counter-page',
  imports: [FormsModule, NgTemplateOutlet, ButtonComponent, FieldComponent, InputDirective, IconComponent],
  template: `
    <main class="mx-auto max-w-[1400px] px-4 py-6 md:px-8 md:py-10 xl:px-12">
      <div class="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 class="font-display text-4xl font-bold text-fg md:text-5xl">Counter</h1>
          @if (clock.day(); as day) {
            <p class="mt-2 text-base text-fg-muted">
              <span class="font-display font-semibold text-fg">{{ format(day.today) }}</span>. Hand out each order in its pickup window.
            </p>
          }
        </div>
        <button ccButton variant="secondary" type="button" (click)="load()" [disabled]="loading()">{{ loading() ? 'Refreshing' : 'Refresh' }}</button>
      </div>

      @if (error()) { <p role="alert" class="mt-6 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</p> }
      @if (success()) { <p role="status" class="mt-6 rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok">{{ success() }}</p> }

      @if (noMenu()) {
        <div class="mt-8 rounded-lg border border-dashed border-rim-strong bg-surface p-8">
          <p class="font-display text-xl font-bold text-fg">No menu is published for today.</p>
          <p class="mt-1 max-w-prose text-sm text-fg-muted">There are no orders to hand out. The canteen manager publishes the menus.</p>
        </div>
      } @else if (orders(); as all) {
        <p class="mt-6 text-base text-fg-muted">
          <span class="font-display font-semibold text-fg">{{ count('Placed') }}</span> to collect,
          <span class="font-display font-semibold text-fg">{{ count('PickedUp') }}</span> picked up,
          <span class="font-display font-semibold text-fg">{{ count('NoShow') }}</span> no-show.
        </p>

        @if (!all.length) {
          <div class="mt-6 rounded-lg border border-dashed border-rim-strong bg-surface p-8">
            <p class="font-display text-xl font-bold text-fg">No orders for today yet.</p>
            <p class="mt-1 max-w-prose text-sm text-fg-muted">
              @if (clock.day()?.todayClosed) { Ordering for today has closed, and nobody ordered. }
              @else { Students can still order. Refresh to see new orders. }
            </p>
          </div>
        } @else {
          @if (!count('Placed')) {
            <p class="mt-4 rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok">Every order is handed out or marked a no-show.</p>
          }

          <cc-field label="Find a student" hint="Type part of a name." class="mt-6 block max-w-md">
            <input ccInput type="search" name="search" autocomplete="off" [(ngModel)]="search" />
          </cc-field>

          @for (window of shown(); track window.start) {
            @if (window.state === 'ended' && !searching()) {
              <details class="group mt-6 rounded-lg border border-rim bg-surface" data-window>
                <summary class="flex min-h-tap cursor-pointer flex-wrap items-center gap-x-3 gap-y-1 px-4 py-2">
                  <span class="font-display text-lg font-bold text-fg">{{ time(window.start) }} to {{ time(window.end) }}</span>
                  <span class="text-sm text-fg-muted">Ended,
                    @if (window.toCollect) { <span class="font-display font-semibold text-fg">{{ window.toCollect }}</span> still to collect }
                    @else { nothing left to collect }
                  </span>
                  <cc-icon name="chevron" class="ml-auto text-fg transition-transform duration-quick ease-out group-open:rotate-180" />
                </summary>
                <div class="border-t border-rim p-4">
                  <ng-container *ngTemplateOutlet="list; context: { $implicit: window }" />
                </div>
              </details>
            } @else {
              <section class="mt-8" [attr.aria-labelledby]="'window-' + window.start" data-window>
                <div class="flex flex-wrap items-center gap-3">
                  <h2 [id]="'window-' + window.start" class="font-display text-2xl font-bold text-fg">{{ time(window.start) }} to {{ time(window.end) }}</h2>
                  @if (window.state === 'now') { <span class="rounded-sm bg-sunken px-2 py-0.5 text-sm font-semibold text-fg">Now</span> }
                  @else if (window.state === 'ended') { <span class="rounded-sm bg-sunken px-2 py-0.5 text-sm font-semibold text-fg-muted">Ended</span> }
                  <span class="text-sm text-fg-muted"><span class="font-display font-semibold text-fg">{{ window.toCollect }}</span> to collect</span>
                </div>
                <div class="mt-3"><ng-container *ngTemplateOutlet="list; context: { $implicit: window }" /></div>
              </section>
            }
          } @empty {
            <p class="mt-6 text-sm text-fg-muted">No order today is for a student named “{{ search().trim() }}”.</p>
          }
        }
      } @else if (loading()) {
        <p class="mt-8 text-sm text-fg-muted">Loading today’s orders.</p>
      }
    </main>

    <ng-template #list let-window>
      <ul class="grid grid-cols-1 gap-3 md:grid-cols-2 xl:grid-cols-3">
        @for (order of visible(window); track order.id) {
          <li class="flex flex-col rounded border border-rim bg-surface p-4" data-order>
            <div class="flex items-start justify-between gap-3">
              <p class="font-display text-lg font-bold text-fg">{{ order.studentName ?? 'Unknown student' }}</p>
              <span class="shrink-0 rounded-sm px-2 py-0.5 text-sm font-semibold" [class]="statusClass[order.status]">{{ statusLabel[order.status] }}</span>
            </div>
            <ul class="mt-2 space-y-1 text-base text-fg">
              @for (line of order.lines; track line.menuItemId) {
                <li><span class="font-display font-semibold">{{ line.quantity }}</span> {{ line.name ?? 'A dish no longer on the list' }}</li>
              }
            </ul>
            @if (order.status === 'Placed') {
              <div class="mt-4 flex flex-wrap gap-2">
                <button ccButton type="button" (click)="pickUp(order)" [disabled]="busy() !== null">{{ busy() === order.id ? 'Saving' : 'Mark picked up' }}</button>
                @if (window.state === 'ended') {
                  <button ccButton variant="secondary" type="button" (click)="noShow(order)" [disabled]="busy() !== null">Mark no-show</button>
                }
              </div>
            }
          </li>
        } @empty {
          <li class="text-sm text-fg-muted">No orders in this window.</li>
        }
      </ul>
    </ng-template>
  `
})
export class CounterPageComponent {
  private readonly ordersApi = inject(OrdersApiService);
  private readonly menus = inject(DailyMenusApiService);
  protected readonly clock = inject(CanteenClockStore);
  protected readonly format = formatMenuDate;
  protected readonly statusLabel = STATUS_LABEL;
  protected readonly statusClass: Record<DayOrder['status'], string> = {
    Placed: 'bg-sunken text-fg', PickedUp: 'bg-ok-soft text-ok', NoShow: 'bg-sunken text-fg-muted', Cancelled: 'bg-sunken text-fg-muted'
  };

  readonly menu = signal<DailyMenu | null>(null);
  readonly orders = signal<DayOrder[] | null>(null);
  readonly noMenu = signal(false);
  readonly loading = signal(false);
  /** The order an action is being sent for; every action waits while one runs. */
  readonly busy = signal<string | null>(null);
  readonly error = signal('');
  readonly success = signal('');
  /** The search box, bound with [(ngModel)]. */
  readonly search = signal('');
  readonly searching = computed(() => this.search().trim() !== '');

  readonly windows = computed<CounterWindow[]>(() => counterWindows(this.menu()?.slots ?? [], this.orders() ?? [], this.clock.nowSeconds()));
  /** While searching, only the windows holding a match (ended ones open too). */
  readonly shown = computed(() => this.searching() ? this.windows().filter(window => this.visible(window).length) : this.windows());

  constructor() { this.load(); }

  visible(window: CounterWindow): DayOrder[] {
    return window.orders.filter(order => matchesStudent(order, this.search()));
  }

  count(status: DayOrder['status']): number {
    return (this.orders() ?? []).filter(order => order.status === status).length;
  }

  time(value: string): string { return value.slice(0, 5); }

  /** Refresh: today from the API's clock, then today's menu (for its windows) and orders together. */
  load(): void {
    this.notify('');
    this.read();
  }

  pickUp(order: DayOrder): void {
    this.act(order, this.ordersApi.markPickedUp(order.id), `${this.nameOf(order)}: picked up.`, 'The order could not be marked picked up.');
  }

  noShow(order: DayOrder): void {
    this.act(order, this.ordersApi.markNoShow(order.id), `${this.nameOf(order)}: marked a no-show.`, 'The order could not be marked a no-show.');
  }

  /** Sends one action, shows its result, then reads the list again whatever the answer. */
  private act(order: DayOrder, request: Observable<void>, done: string, fallback: string): void {
    this.busy.set(order.id);
    request.subscribe({
      next: () => { this.notify(done); this.read(() => this.busy.set(null)); },
      error: (error: unknown) => { this.notify('', problemMessage(error, fallback)); this.read(() => this.busy.set(null)); }
    });
  }

  private read(after: () => void = () => undefined): void {
    this.loading.set(true);
    this.clock.load().subscribe({
      next: settings => forkJoin([this.menuOf(settings.today), this.ordersApi.getDay(settings.today)]).subscribe({
        next: ([menu, day]) => {
          this.menu.set(menu);
          this.noMenu.set(menu === null && !day.items.length);
          this.orders.set(day.items);
          this.loading.set(false);
          after();
        },
        error: (error: unknown) => this.failed(error, 'Today’s orders could not be loaded. Try Refresh.', after)
      }),
      error: (error: unknown) => this.failed(error, 'The canteen settings could not be loaded. Try Refresh.', after)
    });
  }

  /** Today's menu, or null when none is published (`DailyMenu.NotFound` is an empty state, not an error). */
  private menuOf(date: string): Observable<DailyMenu | null> {
    return this.menus.getByDate(date).pipe(
      catchError((error: unknown) => problemCode(error) === 'DailyMenu.NotFound' ? of(null) : throwError(() => error)));
  }

  private failed(error: unknown, fallback: string, after: () => void): void {
    this.loading.set(false);
    this.notify('', problemMessage(error, fallback));
    after();
  }

  private nameOf(order: DayOrder): string { return order.studentName ?? 'The order'; }

  /** One banner at a time: a success clears the last error and an error the last success. */
  private notify(message: string, error = ''): void {
    this.success.set(message);
    this.error.set(error);
  }
}
