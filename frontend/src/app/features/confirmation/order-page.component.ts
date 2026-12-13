import { Component, DestroyRef, computed, effect, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { OrderStatus, StudentOrder } from '../../core/models/api.models';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { OrdersApiService } from '../../core/api/orders-api.service';
import { problemMessage } from '../../core/api/api-error';
import { formatMenuDate, isClosed } from '../../core/time/canteen-time';
import { IconComponent } from '../../shared/icon.component';
import { ButtonComponent } from '../../shared/ui/button.component';
import { QrCodeComponent } from '../../shared/ui/qr-code.component';
import { orderQrText } from '../../shared/ui/qr';
import { RonPipe } from '../../shared/ui/ron.pipe';

/**
 * One of the student's orders at `/orders/:id`, shown as the ticket's tear-off stub with the pickup time large (README
 * §8.5): where placing an order lands, and a URL that still works after a reload. The API has no route for one order,
 * so the page finds it among the student's orders (newest first, so a new order is on the first page). After a change
 * is saved (`?changed=1`) it says so; while the order can still change, Change order opens it on the menu (R20). When
 * the page opens straight after the order was placed (`?placed=1`) or changed, the ticket prints: it slides down out of
 * the counter (D51, `animate-print`), never under reduced motion (styles.css turns every animation off). While the order
 * waits to be picked up it carries a QR code of its id (D64), which the counter scans to find it. Once picked up, and
 * while the API says it can be rated (`canRate`, R31), each dish has a thumbs up and a thumbs down (route 42, D65),
 * saved at once; a pressed one stays pressed, and pressing the other changes the rating.
 */
/** A query flag such as `?changed=1`: present and not `0` or `false`. */
function flag(value: unknown): boolean {
  return !!value && value !== '0' && value !== 'false';
}

@Component({
  selector: 'cc-order-page',
  imports: [RouterLink, IconComponent, ButtonComponent, QrCodeComponent, RonPipe],
  template: `
    <main class="grid place-items-center px-4 py-10 md:min-h-[calc(100vh-4rem)] md:px-12 md:py-16">
      @if (order(); as placed) {
        <section class="w-full max-w-[520px] rounded-lg border border-rim bg-surface p-6 text-fg shadow-lift md:p-10"
          [class.animate-print]="printed()" [attr.data-printed]="printed() ? '' : null">
          <div class="flex items-center gap-4">
            @if (placed.status === 'Placed') {
              <span class="grid h-12 w-12 shrink-0 place-items-center rounded bg-ok-soft text-ok"><cc-icon name="check" class="h-6 w-6" /></span>
            }
            <div>
              <h1 class="font-display text-3xl font-bold leading-tight">
                @if (placed.status !== 'Placed') { <ng-container i18n="@@order.heading">Order {{ number() }}</ng-container> }
                @else if (changed()) { <ng-container i18n="@@order.changed">Order changed.</ng-container> }
                @else { <ng-container i18n="@@order.onItsWay">Lunch is on its way.</ng-container> }
              </h1>
              <p class="text-sm text-fg-muted">
                @if (placed.status === 'Placed') { <ng-container i18n="@@order.withKitchen">Order <span class="font-display font-bold text-fg">{{ number() }}</span> is with the kitchen.</ng-container> }
                @else { {{ statusText(placed.status) }} }
              </p>
            </div>
          </div>
          <div class="perforation -mx-6 mb-6 mt-7 md:-mx-10" aria-hidden="true"></div>
          <p class="text-sm font-semibold">
            @if (isToday()) { <ng-container i18n="@@order.pickUpToday">Pick it up today</ng-container> }
            @else { <ng-container i18n="@@order.pickUpOn">Pick it up on {{ day() }}</ng-container> }
          </p>
          <p class="mt-1 font-display text-6xl font-bold leading-none md:text-7xl">{{ placed.pickupStart.slice(0, 5) }}</p>
          <ul class="mt-6 flex flex-wrap gap-2" aria-label="Dishes" i18n-aria-label="@@order.dishes">
            @for (line of placed.lines; track line.menuItemId) { <li class="rounded border border-rim bg-canvas px-3 py-1 text-sm"><span class="font-display font-bold">{{ line.quantity }}</span> × {{ line.name || menuItem }}</li> }
          </ul>
          <p class="mt-4 flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1 text-sm" data-payment>
            <span class="flex items-center gap-2 text-fg-muted"><cc-icon name="wallet" class="h-5 w-5 shrink-0" />{{ paymentText(placed) }}</span>
            <span class="font-display text-lg font-bold">{{ placed.total | ron }}</span>
          </p>
          @if (placed.status === 'Placed') {
            <div class="mt-6 flex items-center gap-4" data-ticket-qr>
              <cc-qr-code [text]="qrText()" [label]="qrLabel()" class="aspect-square w-36 shrink-0 md:w-40" />
              <p class="text-sm leading-6 text-fg-muted" i18n="@@order.qrHint">Show this code at the counter: staff scan it to find your order.</p>
            </div>
          }
          @if (placed.canRate) {
            <section class="mt-8" aria-labelledby="rate-heading" data-rating>
              <h2 id="rate-heading" class="font-display text-xl font-bold" i18n="@@order.rate.heading">How was it?</h2>
              <p class="mt-1 text-sm leading-6 text-fg-muted" i18n="@@order.rate.hint">Rate each dish: it tells the kitchen what to cook again. You can change a rating for a week after this day.</p>
              <ul class="mt-4 grid gap-2" aria-label="Dishes to rate" i18n-aria-label="@@order.rate.dishes">
                @for (line of placed.lines; track line.menuItemId) {
                  <li class="flex items-center justify-between gap-3 rounded border border-rim bg-canvas py-1 pl-3 pr-1" [attr.data-rate-dish]="line.menuItemId">
                    <span class="min-w-0 text-sm">{{ line.name || menuItem }}</span>
                    <div class="flex shrink-0 gap-1" role="group" [attr.aria-label]="labels.rateOf(line.name || menuItem)">
                      <button type="button" data-thumb="up" aria-label="Thumbs up" i18n-aria-label="@@order.rate.up"
                        [attr.aria-pressed]="line.liked === true" [attr.aria-disabled]="rating() ? true : null" (click)="rate(line.menuItemId, line.name || menuItem, true)"
                        class="grid h-tap w-11 place-items-center rounded border" [class]="thumbClass(line.liked === true)">
                        <cc-icon name="thumb-up" class="h-5 w-5" />
                      </button>
                      <button type="button" data-thumb="down" aria-label="Thumbs down" i18n-aria-label="@@order.rate.down"
                        [attr.aria-pressed]="line.liked === false" [attr.aria-disabled]="rating() ? true : null" (click)="rate(line.menuItemId, line.name || menuItem, false)"
                        class="grid h-tap w-11 place-items-center rounded border" [class]="thumbClass(line.liked === false)">
                        <cc-icon name="thumb-down" class="h-5 w-5" />
                      </button>
                    </div>
                  </li>
                }
              </ul>
              <div class="mt-3" aria-live="polite" data-rate-message>
                @if (rateError()) { <p role="alert" class="rounded border border-danger/40 bg-danger-soft px-3 py-2 text-sm font-semibold text-danger">{{ rateError() }}</p> }
                @else if (rateSaid()) { <p role="status" class="text-sm text-fg-muted">{{ rateSaid() }}</p> }
              </div>
            </section>
          }
          @if (canChange()) {
            <p class="mt-6 max-w-sm text-sm leading-6 text-fg-muted">
              @if (isToday()) { <ng-container i18n="@@order.changeUntilToday">Changed your mind? Change or cancel it until {{ canteen()?.cutoff }} today.</ng-container> }
              @else { <ng-container i18n="@@order.changeUntilOn">Changed your mind? Change or cancel it until {{ canteen()?.cutoff }} on {{ day() }}.</ng-container> }
            </p>
            <a ccButton variant="secondary" routerLink="/" [queryParams]="{ day: placed.menuDate, change: placed.id }" class="mt-4 no-underline" i18n="@@order.change">Change order</a>
          }
          <div class="mt-8 grid grid-cols-1 gap-3 sm:grid-cols-2">
            <a ccButton variant="secondary" routerLink="/orders" class="no-underline" i18n="@@nav.myOrders">My orders</a>
            <a ccButton routerLink="/" class="no-underline" i18n="@@order.backToMenu">Back to menu</a>
          </div>
        </section>
      } @else if (!loading()) {
        <section class="w-full max-w-[520px] rounded-lg border border-rim bg-surface p-6 md:p-10">
          <h1 class="font-display text-3xl font-bold text-fg" i18n="@@order.notFound">Order not found</h1>
          <p class="mt-2 text-sm leading-6 text-fg-muted">
            @if (error()) { {{ error() }} } @else { <ng-container i18n="@@order.notYours">This order is not among your orders.</ng-container> }
          </p>
          <a ccButton variant="secondary" routerLink="/orders" class="mt-6 no-underline" i18n="@@nav.myOrders">My orders</a>
        </section>
      }
    </main>
  `
})
export class OrderPageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly clock = inject(CanteenClockStore);
  private readonly ordersApi = inject(OrdersApiService);
  /** From the URL (`withComponentInputBinding`). */
  readonly id = input('');
  /** `?changed=1` after a change is saved (R20). */
  readonly changed = input(false, { transform: flag });
  /** `?placed=1` straight after the order was placed. */
  readonly placed = input(false, { transform: flag });
  /** The ticket prints when the page opens from placing or changing the order. */
  readonly printed = computed(() => this.placed() || this.changed());
  readonly order = signal<StudentOrder | null>(null);
  readonly canteen = this.clock.day;
  readonly loading = signal(true);
  readonly error = signal('');
  /** A dish the API no longer names. */
  readonly menuItem = $localize`:@@order.menuItem:Menu item`;
  /** The order is for the canteen's today (D31). */
  readonly isToday = computed(() => {
    const order = this.order();
    return !!order && order.menuDate === this.canteen()?.today;
  });
  /** The order's day in a sentence ("Wed 25 Nov"); read only while an order shows (empty before). */
  readonly day = computed(() => {
    const order = this.order();
    return order ? formatMenuDate(order.menuDate) : '';
  });
  readonly number = computed(() => `#${(this.order()?.id ?? '').slice(-6).toUpperCase()}`);
  /** What the ticket's QR code holds (D64); read only while an order shows (empty before). */
  readonly qrText = computed(() => {
    const order = this.order();
    return order ? orderQrText(order.id) : '';
  });
  readonly qrLabel = computed(() => {
    const number = this.number();
    return $localize`:@@order.qrLabel:QR code of order ${number}:number:`;
  });
  /** A hint only (R20): a placed order before its day's cutoff, from the API's clock. */
  readonly canChange = computed(() => {
    const order = this.order();
    const canteen = this.canteen();
    return !!order && order.status === 'Placed' && !!canteen && !isClosed(order.menuDate, canteen);
  });

  /** The dish whose rating is on its way to the API; the buttons ignore presses meanwhile (route 42). */
  readonly rating = signal<string | null>(null);
  readonly rateError = signal('');
  readonly rateSaid = signal('');
  protected readonly labels = {
    rateOf: (dish: string) => $localize`:@@order.rate.of:Rate ${dish}:dish:`
  };

  constructor() {
    // Loads again when the id changes while the page stays (one order's page to another's).
    effect(() => this.load(this.id()));
  }

  /** An order's status as a sentence, beside its number. */
  private readonly statusTexts: Record<OrderStatus, string> = {
    Placed: $localize`:@@order.status.placed:Placed.`,
    PickedUp: $localize`:@@order.status.pickedUp:Picked up.`,
    NoShow: $localize`:@@order.status.noShow:Not collected.`,
    Cancelled: $localize`:@@order.status.cancelled:Cancelled.`
  };

  /** How the order is paid (R32), as its status leaves it: a cancelled wallet order was refunded in full (R33). */
  paymentText(order: StudentOrder): string {
    if (order.payment === 'Wallet') {
      return order.status === 'Cancelled'
        ? $localize`:@@order.pay.refunded:Refunded to your wallet`
        : $localize`:@@order.pay.wallet:Paid from your wallet`;
    }
    switch (order.status) {
      case 'Placed': return $localize`:@@order.pay.atCounter:Pay at the counter when you pick it up`;
      case 'PickedUp': return $localize`:@@order.pay.paidAtCounter:Paid at the counter`;
      default: return $localize`:@@order.pay.nothing:Nothing to pay`;
    }
  }

  statusText(status: OrderStatus): string {
    return this.statusTexts[status];
  }

  /** A pressed thumb is the chosen option (`bg-action`); the hover is on the other only, so it never repaints the chosen. */
  thumbClass(pressed: boolean): string {
    return pressed ? 'border-action bg-action text-on-action' : 'border-rim-strong bg-surface text-fg hover:bg-sunken';
  }

  /**
   * Saves one dish's rating at once (R31). Pressing the thumb already pressed sends nothing: a rating can be changed,
   * never taken back. The buttons stay enabled while it saves (aria-disabled), so the focus stays where it was.
   */
  rate(menuItemId: string, dish: string, liked: boolean): void {
    const order = this.order();
    const line = order?.lines.find(candidate => candidate.menuItemId === menuItemId);
    if (!order || !line || this.rating() || line.liked === liked) return;
    this.rating.set(menuItemId);
    this.ordersApi.rateDishes(order.id, [{ menuItemId, liked }]).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.order.update(current => current && {
          ...current,
          lines: current.lines.map(candidate => candidate.menuItemId === menuItemId ? { ...candidate, liked } : candidate)
        });
        this.rateError.set('');
        this.rateSaid.set(liked
          ? $localize`:@@order.rate.savedUp:Saved: thumbs up for ${dish}:dish:.`
          : $localize`:@@order.rate.savedDown:Saved: thumbs down for ${dish}:dish:.`);
        this.rating.set(null);
      },
      error: (error: unknown) => {
        this.rateSaid.set('');
        this.rateError.set(problemMessage(error, $localize`:@@order.rate.failed:Your rating could not be saved. Please try again.`));
        this.rating.set(null);
      }
    });
  }

  private load(id: string): void {
    this.loading.set(true);
    this.error.set('');
    forkJoin({ settings: this.clock.load(), orders: this.ordersApi.getMyOrders() }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: ({ orders }) => {
        this.order.set(orders.items.find(order => order.id === id) ?? null);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.order.set(null);
        this.error.set(problemMessage(error, $localize`:@@orders.loadFailed:Your orders could not be loaded. Please try again.`));
        this.loading.set(false);
      }
    });
  }
}
