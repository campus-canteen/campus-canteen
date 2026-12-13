import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, forkJoin, of, switchMap } from 'rxjs';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { DailyMenusApiService } from '../../core/api/daily-menus-api.service';
import { MenuItemsApiService } from '../../core/api/menu-items-api.service';
import { problemMessage } from '../../core/api/api-error';
import { DailyMenu, IsoDate, MenuDish, Product } from '../../core/models/api.models';
import { addDays, dayLabel, formatMenuDate, isClosed } from '../../core/time/canteen-time';
import { ButtonComponent } from '../../shared/ui/button.component';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';
import { FOOD_FILL, categoryLabel, foodTone } from '../../shared/ui/food';
import { plural } from '../../core/state/plural';
import { DAYS_AHEAD, dishesOf, servingLine } from '../menu/serving-line';

/** One published day of the week page: its menu, and the portions left of each dish on it. */
interface WeekDay { menu: DailyMenu; left: ReadonlyMap<string, number> }

/**
 * The next published menus at a glance (D11: any published menu, until its own cutoff), from the canteen's today on, as
 * many as the menu page offers, as one table (D51, UI4): a column per day, with its state (open or closed, from the API's
 * clock, D31) and a link to the menu page for that day (`/?day=`), where the student orders; a row per dish of any of
 * those menus, in serving-line order, with the portions left that day, *Sold out*, or a dash when the dish is not on it.
 */
@Component({
  selector: 'cc-week-page',
  imports: [RouterLink, ButtonComponent, TableFrameComponent, TableComponent],
  template: `
    <main class="mx-auto max-w-[1100px] px-4 py-6 md:px-8 md:py-10 xl:px-12">
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl" i18n="@@week.title">This week</h1>
      <p class="mt-3 max-w-prose text-base text-fg-muted" i18n="@@week.intro">Every menu the canteen has published for the next two weeks.</p>

      @if (loading()) {
        <div class="mt-8 rounded border border-rim bg-surface p-10 text-center text-sm text-fg-muted" role="status" i18n="@@menus.loading">Loading the menus…</div>
      } @else if (error()) {
        <div class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger" role="alert">{{ error() }}</div>
      } @else if (days().length) {
        <cc-table-frame class="mt-8" label="Menus by day" i18n-label="@@week.table">
          <table ccTable [stickyFirst]="true" data-week>
            <thead>
              <tr>
                <th scope="col" class="align-bottom" i18n="@@week.dish">Dish</th>
                @for (day of days(); track day.menu.id) {
                  <th scope="col" class="min-w-[9.5rem] align-top" [attr.data-day]="day.menu.date">
                    <span class="block font-display text-base font-bold text-fg">{{ label(day.menu.date) }}</span>
                    <span class="mt-1 inline-block rounded px-2 py-0.5 font-semibold" [class]="closed(day.menu.date) ? 'bg-closed-soft text-closed' : 'bg-ok-soft text-ok'">
                      @if (closed(day.menu.date)) { <ng-container i18n="@@week.closed">Closed</ng-container> }
                      @else { <ng-container i18n="@@week.openUntil">Open until {{ clock.day()?.cutoff }}</ng-container> }
                    </span>
                    <!-- Its own block: the button's inline-flex would win over a flex class and sit beside the label. -->
                    <span class="mt-2 block">
                      <a ccButton [variant]="closed(day.menu.date) ? 'secondary' : 'primary'" [routerLink]="['/']" [queryParams]="{ day: day.menu.date }" class="w-full no-underline">
                        @if (closed(day.menu.date)) {
                          <ng-container i18n="@@week.seeMenu">See the menu<span class="sr-only"> {{ forDay(day.menu.date) }}</span></ng-container>
                        } @else {
                          <ng-container i18n="@@week.order">Order<span class="sr-only"> {{ forDay(day.menu.date) }}</span></ng-container>
                        }
                      </a>
                    </span>
                  </th>
                }
              </tr>
            </thead>
            <tbody>
              @for (dish of dishes(); track dish.id) {
                <tr [attr.data-dish]="dish.id">
                  <td class="min-w-[9rem]">
                    <span class="flex items-baseline gap-2">
                      <span class="h-2.5 w-2.5 shrink-0 rounded-sm" [class]="fill(dish.category)" aria-hidden="true"></span>
                      <span class="min-w-0">
                        <span class="block font-semibold text-fg">{{ dish.name }}</span>
                        <span class="block text-fg-muted">{{ categoryLabel(dish.category) }}</span>
                      </span>
                    </span>
                  </td>
                  @for (day of days(); track day.menu.id) {
                    @let left = day.left.get(dish.id);
                    <td class="font-display">
                      @if (left === undefined) {
                        <span class="text-fg-muted" aria-hidden="true">–</span><span class="sr-only" i18n="@@week.notOnMenu">Not on this menu</span>
                      } @else if (left > 0) {
                        <span class="font-semibold text-fg">{{ left }}</span>&ngsp;<span class="text-fg-muted">{{ leftWord(left) }}</span>
                      } @else {
                        <span class="font-bold text-soldout" i18n="@@dish.soldOut">Sold out</span>
                      }
                    </td>
                  }
                </tr>
              }
            </tbody>
          </table>
        </cc-table-frame>
      } @else {
        <div class="mt-8 rounded-lg border border-dashed border-rim-strong p-10 text-center">
          <p class="font-display text-xl font-bold text-fg" i18n="@@menus.none">No menu published yet</p>
          <p class="mt-1 text-sm text-fg-muted" i18n="@@week.noneHint">The canteen has not published a menu for the next two weeks. Check again later.</p>
        </div>
      }
    </main>
  `
})
export class WeekPageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly menusApi = inject(DailyMenusApiService);
  private readonly productsApi = inject(MenuItemsApiService);
  readonly clock = inject(CanteenClockStore);
  readonly days = signal<WeekDay[]>([]);
  /** Every dish on any of the days, once, in serving-line order (the table's rows). */
  readonly dishes = signal<MenuDish[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');

  constructor() {
    this.clock.load().pipe(
      switchMap(settings => forkJoin({
        menus: this.menusApi.getRange(settings.today, addDays(settings.today, DAYS_AHEAD)),
        products: this.productsApi.getProducts()
      })),
      catchError((error: unknown) => {
        this.error.set(problemMessage(error, $localize`:@@menus.loadFailed:The menus could not be loaded. Please try again.`));
        return of({ menus: { items: [] as DailyMenu[] }, products: { items: [] as Product[] } });
      }),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe(({ menus, products }) => {
      const sorted = [...menus.items].sort((a, b) => a.date.localeCompare(b.date));
      const dishes = new Map(sorted.flatMap(menu => dishesOf(menu, products.items)).map(dish => [dish.id, dish]));
      this.dishes.set(servingLine([...dishes.values()]).flatMap(group => group.dishes));
      this.days.set(sorted.map(menu => ({ menu, left: new Map(dishesOf(menu, products.items).map(dish => [dish.id, dish.portionsLeft])) })));
      this.loading.set(false);
    });
  }

  label(date: IsoDate): string {
    return dayLabel(date, this.clock.day()?.today);
  }

  /** The end of the link's full name, for a screen reader: "for today" or "for Tue 3 Nov". */
  forDay(date: IsoDate): string {
    const formatted = formatMenuDate(date);
    return date === this.clock.day()?.today ? $localize`:@@week.forToday:for today` : $localize`:@@week.forDate:for ${formatted}:date:`;
  }

  /** The word after a count of portions left ("12 left"). */
  leftWord(left: number): string {
    return plural(left, {
      one: $localize`:@@week.left.one:left`,
      few: $localize`:@@week.left.few:left`,
      other: $localize`:@@week.left.other:left`
    });
  }

  closed(date: IsoDate): boolean {
    const day = this.clock.day();
    return !!day && isClosed(date, day);
  }

  protected readonly categoryLabel = categoryLabel;

  fill(category: string): string {
    return FOOD_FILL[foodTone(category)];
  }
}
