import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { catchError, forkJoin, of, switchMap } from 'rxjs';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { DailyMenusApiService } from '../../core/api/daily-menus-api.service';
import { MenuItemsApiService } from '../../core/api/menu-items-api.service';
import { problemMessage } from '../../core/api/api-error';
import { DailyMenu, IsoDate, Product } from '../../core/models/api.models';
import { addDays, formatMenuDate, isClosed } from '../../core/time/canteen-time';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FOOD_FILL, foodTone } from '../../shared/ui/food';
import { DAYS_AHEAD, DishGroup, dishesOf, servingLine } from '../menu/serving-line';

/** One published day of the week page. */
interface WeekDay { menu: DailyMenu; line: DishGroup[] }

/**
 * The next published menus at a glance (D11: any published menu, until its own cutoff), from the canteen's today on, as
 * many as the menu page offers: per day its state (open or closed, from the API's clock, D31) and its dishes by category
 * with the portions left. Each day links to the menu page for that day (`/?day=`), where the student orders.
 */
@Component({
  selector: 'cc-week-page',
  imports: [RouterLink, ButtonComponent],
  template: `
    <main class="mx-auto max-w-[1100px] px-4 py-6 md:px-8 md:py-10 xl:px-12">
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl">This week</h1>
      <p class="mt-3 max-w-prose text-base text-fg-muted">Every menu the canteen has published for the next two weeks.</p>

      @if (loading()) {
        <div class="mt-8 rounded border border-rim bg-surface p-10 text-center text-sm text-fg-muted" role="status">Loading the menus…</div>
      } @else if (error()) {
        <div class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger" role="alert">{{ error() }}</div>
      } @else {
        <ol class="mt-8 space-y-4">
          @for (day of days(); track day.menu.id) {
            <li class="rounded-lg border border-rim bg-surface">
              <article [attr.aria-label]="label(day.menu.date)">
                <div class="flex flex-wrap items-center justify-between gap-3 border-b border-rim px-4 py-3 md:px-6">
                  <h2 class="font-display text-xl font-bold text-fg">{{ label(day.menu.date) }}</h2>
                  <span class="rounded border px-2 py-0.5 text-sm font-semibold" [class]="closed(day.menu.date) ? 'border-closed/40 bg-closed-soft text-closed' : 'border-ok/40 bg-ok-soft text-ok'">
                    {{ closed(day.menu.date) ? 'Closed' : 'Open until ' + clock.day()?.cutoff }}
                  </span>
                </div>
                <div class="grid gap-4 px-4 py-4 sm:grid-cols-2 md:px-6 lg:grid-cols-4">
                  @for (group of day.line; track group.category) {
                    <div>
                      <h3 class="flex items-center gap-2 text-sm font-semibold text-fg-muted">
                        <span class="h-2.5 w-2.5 shrink-0 rounded-sm" [class]="fill(group.category)" aria-hidden="true"></span>{{ group.category }}
                      </h3>
                      <ul class="mt-2 space-y-1">
                        @for (dish of group.dishes; track dish.id) {
                          <li class="flex items-baseline justify-between gap-3 text-sm text-fg">
                            <span class="min-w-0">{{ dish.name }}</span>
                            <span class="shrink-0 font-display" [class]="dish.portionsLeft > 0 ? 'text-fg-muted' : 'font-bold text-soldout'">{{ dish.portionsLeft > 0 ? dish.portionsLeft + ' left' : 'Sold out' }}</span>
                          </li>
                        }
                      </ul>
                    </div>
                  }
                </div>
                <div class="px-4 pb-4 md:px-6">
                  <a ccButton [variant]="closed(day.menu.date) ? 'secondary' : 'primary'" [routerLink]="['/']" [queryParams]="{ day: day.menu.date }" class="w-full no-underline sm:w-auto">
                    {{ closed(day.menu.date) ? 'See the menu' : day.menu.date === clock.day()?.today ? 'Order for today' : 'Order for ' + formatDate(day.menu.date) }}
                  </a>
                </div>
              </article>
            </li>
          } @empty {
            <li class="rounded-lg border border-dashed border-rim-strong p-10 text-center">
              <p class="font-display text-xl font-bold text-fg">No menu published yet</p>
              <p class="mt-1 text-sm text-fg-muted">The canteen has not published a menu for the next two weeks. Check again later.</p>
            </li>
          }
        </ol>
      }
    </main>
  `
})
export class WeekPageComponent {
  private readonly menusApi = inject(DailyMenusApiService);
  private readonly productsApi = inject(MenuItemsApiService);
  readonly clock = inject(CanteenClockStore);
  readonly days = signal<WeekDay[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly formatDate = formatMenuDate;

  constructor() {
    this.clock.load().pipe(
      switchMap(settings => forkJoin({
        menus: this.menusApi.getRange(settings.today, addDays(settings.today, DAYS_AHEAD)),
        products: this.productsApi.getProducts()
      })),
      catchError((error: unknown) => {
        this.error.set(problemMessage(error, 'The menus could not be loaded. Please try again.'));
        return of({ menus: { items: [] as DailyMenu[] }, products: { items: [] as Product[] } });
      })
    ).subscribe(({ menus, products }) => {
      this.days.set([...menus.items].sort((a, b) => a.date.localeCompare(b.date))
        .map(menu => ({ menu, line: servingLine(dishesOf(menu, products.items)) })));
      this.loading.set(false);
    });
  }

  label(date: IsoDate): string {
    return date === this.clock.day()?.today ? `Today, ${formatMenuDate(date)}` : formatMenuDate(date);
  }

  closed(date: IsoDate): boolean {
    const day = this.clock.day();
    return !!day && isClosed(date, day);
  }

  fill(category: string): string {
    return FOOD_FILL[foodTone(category)];
  }
}
