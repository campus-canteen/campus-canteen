import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { MenuItemsApiService } from '../../core/api/menu-items-api.service';
import { ReportsApiService } from '../../core/api/reports-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { DailyReport, MenuDish, Product } from '../../core/models/api.models';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { formatMenuDate } from '../../core/time/canteen-time';
import { servingLine } from '../menu/serving-line';
import { ButtonComponent } from '../../shared/ui/button.component';
import { PanComponent } from '../../shared/ui/pan.component';
import { WindowLoadComponent } from './window-load.component';

/**
 * The manager's today (README §8.5): the canteen's day read from the kitchen side. Today's report (UC-17) gives the
 * orders per pickup window and the portions left per dish; the dishes join it for their category and price, so the
 * line reads like the students' serving line. Sold-out dishes are named first. Refresh asks the API again; nothing
 * here changes data.
 */
@Component({
  selector: 'cc-today-page',
  imports: [RouterLink, ButtonComponent, PanComponent, WindowLoadComponent],
  template: `
    <main class="mx-auto max-w-[1400px] px-4 py-6 md:px-8 md:py-10 xl:px-12">
      <div class="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 class="font-display text-4xl font-bold text-fg md:text-5xl">Today</h1>
          @if (clock.day(); as day) {
            <p class="mt-2 text-base text-fg-muted">
              <span class="font-display font-semibold text-fg">{{ format(day.today) }}</span>.
              @if (clock.countdown()) { Students can order for another <span class="whitespace-nowrap font-display font-semibold text-fg">{{ clock.countdown() }}</span>, until {{ day.cutoff }}. }
              @else { Ordering for today closed at {{ day.cutoff }}. }
            </p>
          }
        </div>
        <button ccButton variant="secondary" type="button" (click)="load()" [disabled]="loading()">{{ loading() ? 'Refreshing' : 'Refresh' }}</button>
      </div>

      @if (error()) { <p role="alert" class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</p> }

      @if (noMenu()) {
        <div class="mt-8 rounded-lg border border-dashed border-rim-strong bg-surface p-8">
          <p class="font-display text-xl font-bold text-fg">No menu is published for today.</p>
          <p class="mt-1 max-w-prose text-sm text-fg-muted">Students see nothing to order until there is one. Publish today’s menu, or a later day’s, in Menus.</p>
          <a ccButton routerLink="/manage/menus" class="mt-5 no-underline">Go to Menus</a>
        </div>
      } @else if (report(); as today) {
        <dl class="mt-8 grid grid-cols-2 divide-rim overflow-hidden rounded-lg border border-rim bg-surface sm:grid-cols-4 sm:divide-x">
          <div class="p-4"><dt class="text-sm text-fg-muted">Ordered</dt><dd class="mt-1 font-display text-2xl font-bold text-fg">{{ today.portionsOrdered }} <span class="text-base font-normal text-fg-muted">of {{ today.portionsTotal }}</span></dd></div>
          <div class="p-4"><dt class="text-sm text-fg-muted">To collect</dt><dd class="mt-1 font-display text-2xl font-bold text-fg">{{ today.toCollect }}</dd></div>
          <div class="border-t border-rim p-4 sm:border-t-0"><dt class="text-sm text-fg-muted">Picked up</dt><dd class="mt-1 font-display text-2xl font-bold text-fg">{{ today.pickedUp }}</dd></div>
          <div class="border-t border-rim p-4 sm:border-t-0"><dt class="text-sm text-fg-muted">No-show</dt><dd class="mt-1 font-display text-2xl font-bold text-fg">{{ today.noShow }}</dd></div>
        </dl>

        <div class="mt-10 grid grid-cols-1 items-start gap-10 lg:grid-cols-[minmax(0,1fr)_340px]">
          <section aria-labelledby="line-heading">
            <h2 id="line-heading" class="font-display text-2xl font-bold text-fg">Portions left</h2>
            @if (soldOut().length) {
              <p class="mt-2 text-sm text-fg"><span class="font-semibold text-soldout">Sold out:</span> {{ soldOut().join(', ') }}.</p>
            } @else {
              <p class="mt-2 text-sm text-fg-muted">No dish has sold out.</p>
            }
            @if (today.turnedAway > 0) {
              <p class="mt-1 text-sm text-fg"><span class="font-semibold">Turned away:</span> {{ today.turnedAway }} {{ today.turnedAway === 1 ? 'portion' : 'portions' }} students asked for when too few were left. {{ turnedAway().join(', ') }}.</p>
            }
            <!-- One grid in serving-line order: each pan names its category, so no heading per category. -->
            <ul class="mt-4 grid grid-cols-1 gap-3 sm:grid-cols-2 xl:grid-cols-3">
              @for (dish of line(); track dish.id) {
                <li><cc-pan [name]="dish.name" [category]="dish.category" [price]="dish.price" [left]="dish.portionsLeft" [total]="dish.portionsTotal" /></li>
              }
            </ul>
          </section>

          <section aria-labelledby="windows-heading">
            <h2 id="windows-heading" class="font-display text-2xl font-bold text-fg">Pickup windows</h2>
            <p class="mt-2 text-sm text-fg-muted">Orders booked in each window, of its places.</p>
            <ol class="mt-4 rounded-lg border border-rim bg-surface">
              @for (window of today.slots; track window.start) {
                <li class="border-b border-rim px-4 py-2 last:border-b-0"><cc-window-load [start]="window.start" [end]="window.end" [booked]="window.booked" [capacity]="window.capacity" /></li>
              } @empty {
                <li class="p-4 text-sm text-fg-muted">Today’s menu has no pickup windows.</li>
              }
            </ol>
          </section>
        </div>
      } @else if (loading()) {
        <p class="mt-8 text-sm text-fg-muted">Loading today’s orders.</p>
      }
    </main>
  `
})
export class TodayPageComponent {
  private readonly reports = inject(ReportsApiService);
  private readonly menuItems = inject(MenuItemsApiService);
  protected readonly clock = inject(CanteenClockStore);
  protected readonly format = formatMenuDate;

  readonly report = signal<DailyReport | null>(null);
  readonly products = signal<Product[]>([]);
  readonly noMenu = signal(false);
  readonly loading = signal(false);
  readonly error = signal('');

  /** The report's dishes joined to the dish list for category and price; a dish missing from the list shows as Other. */
  readonly dishes = computed<MenuDish[]>(() => {
    const byId = new Map(this.products().map(product => [product.id, product]));
    return (this.report()?.dishes ?? []).map(dish => {
      const product = byId.get(dish.menuItemId);
      return {
        id: dish.menuItemId, name: dish.name ?? product?.name ?? 'Unnamed dish', category: product?.category ?? 'Other',
        price: product?.price ?? 0, isActive: product?.isActive ?? true, portionsLeft: dish.portionsLeft, portionsTotal: dish.portionsTotal
      };
    });
  });
  /** The dishes in serving-line order (soup, main, side, dessert, then the rest; by name in each). */
  readonly line = computed(() => servingLine(this.dishes()).flatMap(group => group.dishes));
  readonly soldOut = computed(() => this.dishes().filter(dish => dish.portionsLeft <= 0).map(dish => dish.name).sort((a, b) => a.localeCompare(b)));
  /** Each dish that turned portions away (R19, D47), by name, with how many: "Tomato soup: 11". */
  readonly turnedAway = computed(() => (this.report()?.dishes ?? [])
    .filter(dish => dish.turnedAway > 0)
    .map(dish => `${dish.name ?? 'Unnamed dish'}: ${dish.turnedAway}`)
    .sort((a, b) => a.localeCompare(b)));

  constructor() { this.load(); }

  /** The clock first (today's date), then today's report and the dishes together. */
  load(): void {
    this.loading.set(true);
    this.error.set('');
    this.clock.load().subscribe({
      next: settings => forkJoin([this.reports.getDaily(settings.today), this.menuItems.getAll()]).subscribe({
        next: ([report, products]) => { this.report.set(report); this.products.set(products.items); this.noMenu.set(false); this.loading.set(false); },
        error: (error: unknown) => {
          this.loading.set(false);
          this.report.set(null);
          if (problemCode(error) === 'DailyMenu.NotFound') { this.noMenu.set(true); return; }
          this.error.set(problemMessage(error, 'Today’s orders could not be loaded. Try Refresh.'));
        }
      }),
      error: (error: unknown) => { this.loading.set(false); this.error.set(problemMessage(error, 'The canteen settings could not be loaded. Try Refresh.')); }
    });
  }
}
