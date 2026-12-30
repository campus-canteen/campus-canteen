import { Component, DestroyRef, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Observable, catchError, forkJoin, of, switchMap } from 'rxjs';
import { ProductCardComponent } from './product-card.component';
import { CartPanelComponent } from '../cart/cart-panel.component';
import { ButtonComponent } from '../../shared/ui/button.component';
import { ChipComponent } from '../../shared/ui/chip.component';
import { IconComponent } from '../../shared/icon.component';
import { FocusRoomDirective } from '../../shared/ui/focus';
import { FOOD_FILL, categoryLabel, foodTone } from '../../shared/ui/food';
import { RonPipe } from '../../shared/ui/ron.pipe';
import { plural } from '../../core/state/plural';
import { AllergenFilterStore } from '../../core/state/allergen-filter.store';
import { MenuItemsApiService } from '../../core/api/menu-items-api.service';
import { DailyMenusApiService } from '../../core/api/daily-menus-api.service';
import { OrdersApiService } from '../../core/api/orders-api.service';
import { WaitlistApiService } from '../../core/api/waitlist-api.service';
import { FavouritesApiService } from '../../core/api/favourites-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { CartStore, OrderAgainResult } from '../../core/state/cart.store';
import { WalletStore } from '../../core/state/wallet.store';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { addDays, dayLabel, formatMenuDate, isClosed, orderDeadline } from '../../core/time/canteen-time';
import { DailyMenu, Guid, IsoDate, Product, StudentOrder, StudentOrdersResponse } from '../../core/models/api.models';
import { DAYS_AHEAD, dishesOf, portionsByCategory, servingLine, starredFirst } from './serving-line';
import { hidesDish } from './allergen-filter';
import { chooseAgainDate, chooseMenuDate } from './choose-menu-date';
import { AllergenFilterComponent } from './allergen-filter.component';
import { MenuHeroComponent } from './menu-hero.component';

/** Shown once per menu page (D49): the UI never says a dish is safe. */
export const ALLERGEN_NOTE = $localize`:@@menu.allergenNote:Allergens are entered by the canteen. If you have an allergy, check at the counter.`;

/** What the menu page loads at once (`fetch`). */
interface MenuPageData {
  menus: { items: DailyMenu[] };
  products: { items: Product[] };
  orders: StudentOrdersResponse;
  /** True when the load failed: its banner says so, and no order is looked up to change or repeat. */
  failed?: true;
}

/**
 * The student's menu (D43's serving line): the published menus from the canteen's today on as day chips, the chosen
 * day's dishes as pans grouped by category with the portions left, and the ticket. On a desktop the ticket is the side
 * panel, where the order is placed; on a phone or tablet a ticket bar above the bottom bar opens the ticket page. It
 * loads everything each time it is shown, so a menu published by the manager, or an order just placed, is always
 * visible. Today, the cutoff and its countdown come from the API (D31). `?day=` (from the week page) chooses the day;
 * otherwise the cart's day, otherwise the first open one. The page opens on the hero band (`cc-menu-hero`, UI5): the
 * day, the cutoff ring and the portions left across the menu. `?change=<order id>` (Change order in My orders and on the
 * order's page) starts changing that placed order (R20): its day, its dishes in the ticket and its window chosen.
 * `?again=<order id>` (*Order again* in My orders, Sprint 9 item 1) puts a past order's dishes on the ticket of the first
 * open day without an order of the student (`chooseAgainDate`) and says what was left out or cut down.
 * Each pan shows its dish's description and allergens; the note above the serving line says, once, who entered them (D49).
 */
@Component({
  selector: 'cc-student-menu-page',
  imports: [RonPipe, FormsModule, RouterLink, ProductCardComponent, MenuHeroComponent, CartPanelComponent, ButtonComponent, ChipComponent, IconComponent, AllergenFilterComponent, FocusRoomDirective],
  template: `
    <main class="mx-auto grid max-w-[1560px] grid-cols-1 gap-8 px-4 pb-28 pt-4 md:px-8 md:pt-8 lg:grid-cols-[minmax(0,1fr)_360px] lg:pb-10 xl:grid-cols-[minmax(0,1fr)_400px] xl:gap-12 xl:px-12">
      <section aria-labelledby="menu-title">
        <cc-menu-hero [heading]="menuDate() ? heading(menuDate()) : lunchMenus" [cutoff]="clock.day()?.cutoff ?? ''" [deadline]="deadline()"
          [today]="!!menuDate() && menuDate() === clock.day()?.today" [closed]="closed(menuDate())" [secondsToCutoff]="clock.secondsToCutoff()"
          [countdown]="clock.countdown()" [dayLabel]="menuDate() ? label(menuDate()) : ''" [portions]="portions()" [soldOut]="soldOut()" />

        <div aria-live="polite">
          @if (againNotice()) { <p role="status" class="mt-5 max-w-prose rounded border border-rim-strong bg-surface p-4 text-sm font-semibold leading-6 text-fg" data-again-notice>{{ againNotice() }}</p> }
        </div>

        @if (loading()) {
          <div class="mt-8 rounded border border-rim bg-surface p-10 text-center text-sm text-fg-muted" role="status" i18n="@@menus.loading">Loading the menus…</div>
        } @else if (menus().length === 0) {
          <div class="mt-6 rounded-lg border border-rim bg-surface p-6 md:p-10">
            @if (error()) {
              <p class="font-display text-2xl font-bold text-fg" i18n="@@menus.didNotLoad">The menus did not load</p>
              <p class="mt-2 max-w-prose text-sm leading-6 text-fg-muted">{{ error() }}</p>
            } @else {
              <p class="font-display text-2xl font-bold text-fg" i18n="@@menus.none">No menu published yet</p>
              <p class="mt-2 max-w-prose text-sm leading-6 text-fg-muted" i18n="@@menu.noneHint">The canteen has not published a menu for today or the next two weeks. Check again later in the day.</p>
            }
          </div>
        } @else {
          <!-- The row scrolls sideways on a phone: padding for the focus ring, and the day the keyboard reaches scrolled clear of the edge. -->
          <div ccFocusRoom class="-mx-1.5 mt-3 flex gap-2 overflow-x-auto px-1.5 py-1 sm:flex-wrap" role="group" aria-label="Menu days" i18n-aria-label="@@menu.days">
            @for (menu of menus(); track menu.id) {
              <button ccChip class="shrink-0" (click)="selectDate(menu.date)" [pressed]="menu.date === menuDate()">
                {{ label(menu.date) }}@if (closed(menu.date)) {<span class="font-normal" i18n="@@menu.dayClosed">closed</span>}
              </button>
            }
          </div>

          <div class="mt-3 flex items-center gap-2">
            <label class="relative block min-w-0 flex-1 sm:max-w-72">
              <span class="sr-only" i18n="@@menu.search">Search this menu</span>
              <cc-icon name="search" class="absolute left-3 top-1/2 -translate-y-1/2 text-fg-muted" />
              <input type="search" [(ngModel)]="search" placeholder="Search this menu" i18n-placeholder="@@menu.search"
                class="h-tap w-full rounded border border-rim-strong bg-surface pl-10 pr-3 text-control text-fg transition-colors duration-quick ease-out placeholder:text-fg-muted hover:border-fg">
            </label>
            <button ccButton variant="secondary" type="button" class="shrink-0" (click)="filterOpen.set(!filterOpen())"
              [attr.aria-expanded]="filterOpen()" aria-controls="allergen-filter-panel" data-allergen-toggle>
              <ng-container i18n="@@menu.filter.toggle">Allergens</ng-container>
              @if (!filterOpen() && allergenFilter.avoided().length) {
                &ngsp;<span class="inline-flex min-w-6 items-center justify-center rounded-sm bg-action px-1.5 py-0.5 font-display text-sm font-bold text-on-action" data-filter-count>{{ allergenFilter.avoided().length }}</span>
              }
              <cc-icon name="chevron" class="shrink-0 transition-transform duration-quick ease-out" [class.rotate-180]="filterOpen()" />
            </button>
          </div>

          @if (filterOpen()) {
            <cc-allergen-filter id="allergen-filter-panel" class="mt-3"
              [avoided]="allergenFilter.avoided()" (toggleAllergen)="allergenFilter.toggle($event)" />
          }

          @if (allergenFilter.avoided().length) {
            <div class="mt-3 flex flex-wrap items-center gap-x-3 gap-y-2" data-filter-status>
              <p class="text-sm font-semibold text-fg" role="status">{{ hiddenText() }}</p>
              @if (!allHidden()) {
                <button ccButton variant="secondary" type="button" (click)="clearAllergens()" i18n="@@menu.filter.showAll">Show all</button>
              }
            </div>
          }

          @if (error()) { <div class="mt-5 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger" role="alert">{{ error() }}</div> }

          <p class="mt-3 text-sm text-fg-muted" data-allergen-note>{{ allergenNote }}</p>

          <!-- A small group takes only the columns it fills, so the next one stands beside it instead of an empty space. -->
          <div class="mt-5 grid grid-cols-1 gap-x-3 gap-y-6 sm:grid-cols-2 xl:grid-cols-3 xl:gap-x-4">
          @for (group of line(); track group.category) {
            <section class="flex min-w-0 flex-col" [class]="span(group.dishes.length)" [attr.aria-label]="categoryLabel(group.category)">
              <h2 class="flex items-center gap-2 font-display text-section font-bold text-fg">
                <span class="h-3 w-3 shrink-0 rounded-sm" [class]="fill(group.category)" aria-hidden="true"></span>{{ categoryLabel(group.category) }}
                <span class="font-normal text-fg-muted">{{ group.dishes.length }}</span>
              </h2>
              <div class="mt-3 grid flex-1 grid-cols-1 items-stretch gap-3 xl:gap-4" [class]="columns(group.dishes.length)">
                @for (dish of group.dishes; track dish.id) {
                  <cc-product-card [product]="dish" [portionsLeft]="dish.portionsLeft" [portionsTotal]="dish.portionsTotal" [maxPerOrder]="dish.maxPerOrder" [inCart]="cart.quantityOf(dish.id)" [ownPortions]="cart.ownPortions(dish.id)" [closed]="closed(menuDate())" (add)="cart.add(dish)"
                    [waiting]="waiting().has(dish.id)" [waitBusy]="waitBusy() === dish.id" [waitError]="waitErrorOf(dish.id)" (toggleWait)="toggleWait(dish.id)"
                    [starred]="starred().has(dish.id)" [starBusy]="starBusy() === dish.id" [starError]="starErrorOf(dish.id)" (toggleStar)="toggleStar(dish.id)"></cc-product-card>
                }
              </div>
            </section>
          } @empty {
            @if (allHidden()) {
              <div class="col-span-full rounded border border-dashed border-rim-strong p-10 text-center" data-all-hidden>
                <p class="text-sm text-fg-muted" i18n="@@menu.filter.allHidden">Every dish on this menu is hidden by your allergen filter.</p>
                <div class="mt-4">
                  <button ccButton variant="secondary" type="button" (click)="clearAllergens()" i18n="@@menu.filter.showAll">Show all</button>
                </div>
              </div>
            } @else {
              <div class="col-span-full rounded border border-dashed border-rim-strong p-10 text-center text-fg-muted" i18n="@@menu.noMatch">No dish on this menu matches “{{ search() }}”.</div>
            }
          }
          </div>
        }
      </section>

      @if (selectedMenu(); as menu) {
        <div class="hidden lg:block">
          <div class="lg:sticky lg:top-24">
            @if (checkoutError()) { <div class="mb-4 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold leading-6 text-danger" role="alert">{{ checkoutError() }}</div> }
            <cc-cart-panel [slots]="menu.slots" [date]="menu.date" [deadline]="closed(menu.date) ? deadline() : ''" [closed]="closed(menu.date)" [placing]="placing()"
              (checkout)="placeOrder()"></cc-cart-panel>
          </div>
        </div>
      }
    </main>

    @if (cart.count() || cart.changing()) {
      <div class="fixed inset-x-0 bottom-[calc(4rem+env(safe-area-inset-bottom))] z-20 border-t border-rim bg-surface px-4 py-3 shadow-lift md:bottom-0 md:px-8 lg:hidden">
        <a routerLink="/ticket" class="mx-auto flex min-h-tap max-w-2xl items-center justify-between gap-4 rounded bg-action px-4 font-semibold text-on-action no-underline">
          <span>{{ ticketBar() }}</span>
          <span class="flex items-center gap-3"><span class="font-display font-bold">{{ cart.total() | ron }}</span><span class="hidden sm:inline" i18n="@@menu.chooseWindow">Choose a window</span></span>
        </a>
      </div>
    }
  `
})
export class StudentMenuPageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly productsApi = inject(MenuItemsApiService);
  private readonly menusApi = inject(DailyMenusApiService);
  private readonly ordersApi = inject(OrdersApiService);
  private readonly router = inject(Router);
  private readonly waitlistApi = inject(WaitlistApiService);
  private readonly favouritesApi = inject(FavouritesApiService);
  readonly clock = inject(CanteenClockStore);
  readonly cart = inject(CartStore);
  private readonly wallet = inject(WalletStore);
  readonly allergenFilter = inject(AllergenFilterStore);
  /** `?day=yyyy-MM-dd` (`withComponentInputBinding`): the day the week page asked for. */
  readonly day = input('');
  /** `?change=<order id>`: the student's placed order to change (R20). */
  readonly change = input('');
  /** `?again=<order id>`: the student's past order whose dishes go on the ticket again (Sprint 9 item 1). */
  readonly again = input('');
  /** What *Order again* did, in words; empty when the page was not opened for it or another day was chosen since. */
  readonly againNotice = signal('');
  /** The search box, bound with [(ngModel)]. */
  readonly search = signal('');
  readonly filterOpen = signal(false);

  readonly menus = signal<DailyMenu[]>([]);
  readonly products = signal<Product[]>([]);
  readonly menuDate = signal<IsoDate>('');
  readonly loading = signal(true);
  readonly placing = signal(false);
  readonly error = signal('');
  readonly checkoutError = signal('');
  /** The dishes of the shown day the student waits for (R41, route 58). */
  readonly waiting = signal<ReadonlySet<Guid>>(new Set());
  /** The dish whose join or leave is on its way. */
  readonly waitBusy = signal<Guid | null>(null);
  /** A refused join or leave, shown under its dish. */
  readonly waitError = signal<{ id: Guid; message: string } | null>(null);
  /** The dishes the student starred (R43, route 61), as each press leaves them. */
  readonly starred = signal<ReadonlySet<Guid>>(new Set());
  /**
   * The stars as read when the page opened: they set the order, so a press changes the star but never moves the card
   * away from the focus; the next visit shows the new order.
   */
  private readonly pinned = signal<ReadonlySet<Guid>>(new Set());
  /** The dish whose star or unstar is on its way. */
  readonly starBusy = signal<Guid | null>(null);
  /** A refused star or unstar, shown under its dish. */
  readonly starError = signal<{ id: Guid; message: string } | null>(null);
  /** Counts the waitlist reads, so only the last one sent may change it. */
  private waitReads = 0;
  /** D49: the canteen enters the allergens, so a student with an allergy checks at the counter. */
  readonly allergenNote = ALLERGEN_NOTE;
  /** The columns a group of `dishes` takes on the page's grid (two from 640 px, three from 1280 px), and its own inside. */
  span(dishes: number): string {
    return dishes === 1 ? '' : dishes === 2 ? 'sm:col-span-2' : 'sm:col-span-2 xl:col-span-3';
  }

  columns(dishes: number): string {
    return dishes === 1 ? '' : dishes === 2 ? 'sm:grid-cols-2' : 'sm:grid-cols-2 xl:grid-cols-3';
  }

  readonly lunchMenus = $localize`:@@menu.lunchMenus:Lunch menus`;
  /** The ticket bar's words: "Ticket, 2 dishes" or "Changing order, 2 dishes". */
  readonly ticketBar = computed(() => {
    const count = this.cart.count();
    const name = this.cart.changing() ? $localize`:@@menu.changingOrder:Changing order` : $localize`:@@nav.ticket:Ticket`;
    return name + plural(count, {
      one: $localize`:@@shell.student.ticketCount.one:, ${count}:count: dish`,
      few: $localize`:@@shell.student.ticketCount.few:, ${count}:count: dishes`,
      other: $localize`:@@shell.student.ticketCount.other:, ${count}:count: dishes`
    });
  });

  readonly selectedMenu = computed(() => this.menus().find(menu => menu.date === this.menuDate()) ?? null);
  readonly dishes = computed(() => {
    const menu = this.selectedMenu();
    return menu ? dishesOf(menu, this.products()) : [];
  });
  readonly hiddenCount = computed(() =>
    this.dishes().filter(dish => hidesDish(dish.allergens, this.allergenFilter.avoided())).length);
  readonly allHidden = computed(() => this.dishes().length > 0 && this.hiddenCount() === this.dishes().length);
  readonly hiddenText = computed(() => {
    const count = this.hiddenCount();
    return plural(count, {
      one: $localize`:@@menu.filter.hidden.one:${count}:count: dish hidden`,
      few: $localize`:@@menu.filter.hidden.few:${count}:count: dishes hidden`,
      other: $localize`:@@menu.filter.hidden.other:${count}:count: dishes hidden`
    });
  });
  readonly line = computed(() => {
    const query = this.search().trim().toLowerCase();
    const avoided = this.allergenFilter.avoided();
    return starredFirst(servingLine(
      this.dishes().filter(dish => dish.name.toLowerCase().includes(query) && !hidesDish(dish.allergens, avoided))), this.pinned());
  });
  /** The chosen menu's portions per category for the hero band, whatever the search or allergen filter shows. */
  readonly portions = computed(() => portionsByCategory(servingLine(this.dishes())));
  readonly soldOut = computed(() => this.dishes().filter(dish => dish.portionsLeft <= 0).length);
  readonly deadline = computed(() => {
    const day = this.clock.day();
    return day && this.menuDate() ? orderDeadline(this.menuDate(), day, this.clock.countdown()) : '';
  });

  constructor() {
    // The ticket's *Pay with* hint (D66): the balance as it is now, after any order or top-up since.
    this.wallet.load();
    // The student's stars (R43): a failed read stars nothing, and a press still asks the API.
    this.favouritesApi.getMine().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: favourites => {
        const ids = new Set(favourites.items.map(item => item.menuItemId));
        this.starred.set(ids);
        this.pinned.set(ids);
      },
      error: () => undefined
    });
    // Loads again when `?day=`, `?change=` or `?again=` changes while the page stays.
    effect(() => {
      const day = this.day();
      const change = this.change();
      const again = this.again();
      untracked(() => this.load(day || undefined, change || undefined, again || undefined));
    });
    // The shown day's waitlist (D70): read again whenever another day is shown.
    effect(() => {
      const date = this.menuDate();
      untracked(() => this.readWaitlist(date));
    });
  }

  starErrorOf(id: Guid): string {
    const error = this.starError();
    return error?.id === id ? error.message : '';
  }

  /** Stars or unstars the dish (R43, routes 62 and 63); a refusal is shown under the dish. */
  toggleStar(id: Guid): void {
    const unstarring = this.starred().has(id);
    this.starBusy.set(id);
    this.starError.set(null);
    const request = unstarring ? this.favouritesApi.unstar(id) : this.favouritesApi.star(id);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.starBusy.set(null);
        this.starred.update(ids => {
          const next = new Set(ids);
          if (unstarring) next.delete(id); else next.add(id);
          return next;
        });
      },
      error: (error: unknown) => {
        this.starBusy.set(null);
        this.starError.set({ id, message: problemMessage(error, $localize`:@@menu.starFailed:Your favourite could not be saved. Please try again.`) });
      }
    });
  }

  waitErrorOf(id: Guid): string {
    const error = this.waitError();
    return error?.id === id ? error.message : '';
  }

  /**
   * Joins or leaves the dish's waitlist for the shown day (R41, routes 59 and 60). A refusal is shown under the dish;
   * `Waitlist.NotSoldOut` means portions came back meanwhile, so the menu is read again to show them.
   */
  toggleWait(id: Guid): void {
    const date = this.menuDate();
    const leaving = this.waiting().has(id);
    this.waitBusy.set(id);
    this.waitError.set(null);
    const request = leaving ? this.waitlistApi.leave(date, id) : this.waitlistApi.join(date, id);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.waitBusy.set(null);
        this.waitReads++;
        this.waiting.update(ids => {
          const next = new Set(ids);
          if (leaving) next.delete(id); else next.add(id);
          return next;
        });
      },
      error: (error: unknown) => {
        this.waitBusy.set(null);
        this.waitError.set({ id, message: problemMessage(error, $localize`:@@menu.waitFailed:This could not be saved. Please try again.`) });
        if (problemCode(error) === 'Waitlist.NotSoldOut') this.load(date);
      }
    });
  }

  /** A failed read leaves no dish marked: the API still answers a join or leave. */
  private readWaitlist(date: IsoDate): void {
    const read = ++this.waitReads;
    this.waiting.set(new Set());
    this.waitError.set(null);
    if (!date) return;
    this.waitlistApi.getMine(date).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: waitlist => { if (read === this.waitReads) this.waiting.set(new Set(waitlist.menuItemIds)); },
      error: () => undefined
    });
  }

  /** "Today's menu, Tue 24 Nov" or "Menu for Wed 25 Nov". */
  heading(date: IsoDate): string {
    const formatted = formatMenuDate(date);
    return date === this.clock.day()?.today ? $localize`:@@menu.headingToday:Today’s menu, ${formatted}:date:` : $localize`:@@menu.heading:Menu for ${formatted}:date:`;
  }

  label(date: IsoDate): string {
    return dayLabel(date, this.clock.day()?.today);
  }

  closed(date: IsoDate): boolean {
    const day = this.clock.day();
    return !!date && !!day && isClosed(date, day);
  }

  protected readonly categoryLabel = categoryLabel;

  fill(category: string): string {
    return FOOD_FILL[foodTone(category)];
  }

  clearAllergens(): void {
    this.allergenFilter.clear();
  }

  selectDate(date: IsoDate): void {
    if (date === this.menuDate()) return;
    this.menuDate.set(date);
    this.checkoutError.set('');
    this.againNotice.set('');
    this.cart.forDate(date, this.dishes(), this.selectedMenu()?.slots ?? []);
    this.cart.keepPickupIn(this.selectedMenu()?.slots ?? []);
  }

  /** Places the order, or saves the change to the order being changed; either way the order's page shows the result. */
  placeOrder(): void {
    const menu = this.selectedMenu();
    if (!menu || !this.cart.items().length || !this.cart.pickupStart()) return;
    this.checkoutError.set('');
    this.placing.set(true);
    this.cart.checkout().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: ({ orderId, changed }) => {
        this.placing.set(false);
        void this.router.navigate(['/orders', orderId], { queryParams: changed ? { changed: 1 } : { placed: 1 } });
      },
      error: (error: unknown) => {
        this.placing.set(false);
        this.checkoutError.set(problemMessage(error, $localize`:@@order.saveFailed:This order could not be saved. Please check availability and try again.`));
        this.load(menu.date);
        this.wallet.load();
      }
    });
  }

  /**
   * Loads the canteen's clock, then the menus from its today on and the active dishes, and the student's orders when
   * `changeId` asks to change one, then shows them (`show`). It keeps `keepDate` (the asked day, else the cart's day)
   * when that is published; otherwise it chooses the first open day (`chooseMenuDate`).
   */
  private load(keepDate?: IsoDate, changeId?: Guid, againId?: Guid): void {
    const wanted = keepDate ?? (this.cart.date() || undefined);
    this.fetch(changeId ?? againId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe(loaded => this.show(loaded, wanted, changeId, againId));
  }

  /** The menus from the canteen's today on, the dishes and, to change or repeat one, the student's orders; a failure says so and gives none. */
  private fetch(orderId?: Guid): Observable<MenuPageData> {
    const noOrders: StudentOrdersResponse = { items: [], page: 1, pageSize: 0, totalCount: 0 };
    return this.clock.load().pipe(
      switchMap(settings => forkJoin({
        menus: this.menusApi.getRange(settings.today, addDays(settings.today, DAYS_AHEAD)),
        products: this.productsApi.getProducts(),
        orders: orderId ? this.ordersApi.getMyOrders() : of(noOrders)
      })),
      catchError((error: unknown) => {
        this.error.set(problemMessage(error, $localize`:@@menus.loadFailed:The menus could not be loaded. Please try again.`));
        return of({ menus: { items: [] as DailyMenu[] }, products: { items: [] as Product[] }, orders: noOrders, failed: true as const });
      })
    );
  }

  /**
   * Shows what `fetch` loaded: the day chosen, whose saved cart the cart loads (D60), then the change started, when the
   * order is still placed and its day is shown, or a past order's dishes put on the ticket (`orderAgain`).
   */
  private show({ menus, products, orders, failed }: MenuPageData, wanted: IsoDate | undefined, changeId?: Guid, againId?: Guid): void {
    this.loading.set(false);
    this.menus.set(menus.items);
    this.products.set(products.items);
    const dates = menus.items.map(menu => menu.date);
    const ordered = new Set(orders.items.filter(order => order.status === 'Placed').map(order => order.menuDate));
    const againDate = againId ? chooseAgainDate(dates, wanted, day => this.closed(day), ordered) : '';
    const date = againDate || chooseMenuDate(dates, wanted, day => this.closed(day));
    this.menuDate.set(date);
    // Order again starts a new order: a change of another order in progress (kept by this tab only) is dropped.
    if (againId && this.cart.changing()) this.cart.reset();
    this.cart.forDate(date, this.dishes(), this.selectedMenu()?.slots ?? []);
    // After a failed load the orders were never read: the load's banner stays, never "cannot be changed" or "not found".
    if (changeId && !failed) this.startChange(orders.items.find(order => order.id === changeId), date);
    if (againId && !failed) this.orderAgain(orders.items.find(order => order.id === againId), againDate);
    this.cart.keepPickupIn(this.selectedMenu()?.slots ?? []);
  }

  /**
   * Puts `order`'s dishes on the ticket of `date` (Sprint 9 item 1) and says what happened. A hint only: an order not
   * found, or no open day free of an order, is said; the API decides when the order is placed.
   */
  private orderAgain(order: StudentOrder | undefined, date: IsoDate): void {
    this.againNotice.set('');
    if (!order) {
      this.againNotice.set($localize`:@@menu.again.notFound:This order could not be found. My orders lists the ones you can order again.`);
      return;
    }
    if (!date) {
      this.againNotice.set($localize`:@@menu.again.noDay:No menu day is open for orders without an order of yours, so nothing was added. Try again when the canteen publishes the next menu.`);
      return;
    }
    this.cart.orderAgain(order, this.dishes()).pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(result => this.againNotice.set(againText(result, order.menuDate, date)));
  }

  /**
   * Fills the ticket with `order` to change it (R20). A hint only: an order no longer placed, or whose day is not shown
   * or closed, is not started and the page says so; the API decides when the change is saved.
   */
  private startChange(order: StudentOrder | undefined, date: IsoDate): void {
    const menu = this.selectedMenu();
    if (!order || order.status !== 'Placed' || order.menuDate !== date || !menu || this.closed(date)) {
      this.error.set($localize`:@@menu.cannotChange:This order can no longer be changed. My orders shows where it stands.`);
      return;
    }

    const left = this.cart.startChange(order, dishesOf(menu, this.products()));
    if (left) this.error.set($localize`:@@menu.dishGone:A dish of this order is no longer offered, so saving the change takes it off the order.`);
  }
}

/** What *Order again* did, in whole sentences: what was added and for which day, then what was left out or cut down. */
export function againText(result: OrderAgainResult, orderDate: IsoDate, date: IsoDate): string {
  const from = formatMenuDate(orderDate);
  const day = formatMenuDate(date);
  if (!result.added) {
    return $localize`:@@menu.again.none:None of the dishes of your order of ${from}:from: can be ordered for ${day}:day:: they are not on its menu or none are left.`;
  }
  const sentences = [$localize`:@@menu.again.added:The dishes of your order of ${from}:from: are on your ticket for ${day}:day: – check them and choose a pickup window.`];
  if (result.missing.length) {
    const names = result.missing.join(', ');
    sentences.push($localize`:@@menu.again.missing:Left out, not on this menu or none left: ${names}:names:.`);
  }
  if (result.fewer.length) {
    const names = result.fewer.join(', ');
    sentences.push($localize`:@@menu.again.fewer:Fewer portions than last time, as many as one order can take now: ${names}:names:.`);
  }
  return sentences.join(' ');
}
