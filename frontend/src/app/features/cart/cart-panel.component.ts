import { Component, LOCALE_ID, computed, inject, input, output } from '@angular/core';
import { CartStore, roundCents } from '../../core/state/cart.store';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { WalletStore } from '../../core/state/wallet.store';
import { IsoDate, PickupSlot } from '../../core/models/api.models';
import { formatMenuDate } from '../../core/time/canteen-time';
import { IconComponent } from '../../shared/icon.component';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FocusRoomDirective, focusWhenRendered } from '../../shared/ui/focus';
import { WindowSlotComponent } from '../../shared/ui/window-slot.component';
import { FOOD_FILL, foodTone } from '../../shared/ui/food';
import { RonPipe, formatRon } from '../../shared/ui/ron.pipe';

/**
 * The cart as the student's ticket (D43): the dishes for the chosen menu day, the cutoff (a countdown on the day itself),
 * the pickup windows as a timetable column (R3, full ones disabled from the API's numbers), and the chosen pickup time
 * set large. The dishes and the window live in `CartStore`; the page that shows the ticket places the order on
 * `checkout`. On a desktop it is the menu's side panel; on a phone or tablet it is the ticket page, where `pinned` puts
 * the chosen window, the total and Place pre-order in a bar above the bottom bar. While it changes a placed order (R20),
 * it says which one, offers Discard changes (the order stays as it was) and saves instead of placing. When the cart
 * could not be loaded from or saved to the API (D60), it says so under the cutoff. *Pay with* (R32, D66) offers the
 * wallet, with the balance after the order from `WalletStore`, or the counter; the wallet is disabled, with the reason,
 * while the balance (the API's) cannot pay the total (R33), and Place pre-order too while it is chosen then. A change
 * keeps the order's method and says what the wallet is charged or refunded.
 */
@Component({
  selector: 'cc-cart-panel',
  imports: [RonPipe, IconComponent, ButtonComponent, WindowSlotComponent, FocusRoomDirective],
  template: `
    <section class="rounded-lg border border-rim bg-surface p-4 text-fg shadow-lift lg:p-5" aria-labelledby="ticket-title">
      <div class="flex items-start justify-between gap-4">
        <div>
          <h2 id="ticket-title" class="font-display text-2xl font-bold leading-none" [class.sr-only]="!titled()" i18n="@@ticket.title">Your ticket</h2>
          <p class="text-sm text-fg-muted" [class.mt-2]="titled()">{{ lunchLine() }}</p>
        </div>
        <span class="grid h-9 min-w-9 place-items-center rounded bg-action px-2 font-display font-bold text-on-action" aria-hidden="true">{{ cart.count() }}</span>
      </div>
      @if (cart.changing(); as change) {
        <div class="mt-4 flex flex-wrap items-center justify-between gap-2 rounded border border-rim bg-sunken px-3 py-2" data-changing>
          <p class="text-sm font-semibold" i18n="@@ticket.changing">Changing order <span class="font-display">#{{ change.orderId.slice(-6).toUpperCase() }}</span></p>
          <button ccButton variant="secondary" (click)="cart.clear()" [disabled]="placing()" i18n="@@ticket.discard">Discard changes</button>
        </div>
      }
      @if (deadline()) {
        <p class="mt-4 flex items-center gap-2 rounded border px-3 py-2 text-sm font-semibold"
          [class]="closed() ? 'border-closed/40 bg-closed-soft text-closed' : 'border-rim bg-sunken text-fg'">
          <cc-icon name="clock" class="shrink-0" />{{ deadline() }}
        </p>
      }
      @if (cart.syncError()) {
        <p class="mt-4 rounded border border-danger/40 bg-danger-soft px-3 py-2 text-sm font-semibold leading-6 text-danger" role="alert" data-sync-error>{{ cart.syncError() }}</p>
      }
      @if (cart.items().length === 0) {
        <div class="my-10 text-center">
          <div class="mx-auto grid h-12 w-12 place-items-center rounded border border-rim bg-sunken text-fg-muted"><cc-icon name="bag"></cc-icon></div>
          @if (cart.changing()) {
            <p class="mt-4 font-semibold" i18n="@@ticket.allOff">Every dish is off this order</p>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@ticket.allOffHint">Add a dish from the menu, or discard the changes and cancel the order in My orders.</p>
          } @else {
            <p class="mt-4 font-semibold" i18n="@@ticket.empty">Your ticket is empty</p>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@ticket.emptyHint">Add a dish from the menu to start it.</p>
          }
        </div>
      } @else {
        <ul class="mt-6 space-y-3" aria-label="Dishes on the ticket" i18n-aria-label="@@ticket.dishes" data-lines>
          @for (item of cart.items(); track item.product.id) {
            <li class="flex items-center gap-3">
              <span class="h-8 w-1.5 shrink-0 rounded-sm" [class]="fill(item.product.category)" aria-hidden="true"></span>
              <div class="min-w-0 flex-1"><p class="text-sm font-semibold leading-5">{{ item.product.name }}</p><p class="font-display text-sm text-fg-muted">{{ cart.priceOf(item) | ron }}</p>
                @if (cart.atShare(item.product)) {<p class="text-xs text-fg-muted" data-share-limit i18n="@@ticket.atMostPerOrder">One order takes at most {{ item.product.maxPerOrder }} of this dish.</p>}</div>
              <div class="flex items-center rounded border border-rim-strong/60">
                <button (click)="less(item.product.id)" [attr.aria-label]="oneLess(item.product.name)" class="grid h-tap w-tap place-items-center rounded hover:bg-sunken"><cc-icon name="minus"></cc-icon></button>
                <span class="w-5 text-center font-display font-bold">{{ item.quantity }}</span>
                <button (click)="cart.add(item.product)" [disabled]="!cart.canAdd(item.product)" [attr.aria-label]="oneMore(item.product.name)" class="grid h-tap w-tap place-items-center rounded hover:bg-sunken disabled:text-rim-strong"><cc-icon name="plus"></cc-icon></button>
              </div>
            </li>
          }
        </ul>

        <div class="perforation -mx-4 mb-6 mt-6 lg:-mx-5" aria-hidden="true"></div>

        <p class="text-sm font-semibold" id="pickup-title" i18n="@@ticket.pickupWindow">Pickup window</p>
        <div ccFocusRoom class="mt-2 flex max-h-80 flex-col overflow-y-auto rounded border border-rim p-1" role="group" aria-labelledby="pickup-title">
          @for (slot of shownSlots(); track slot.id) {
            <button ccWindowSlot [start]="slot.start" [end]="slot.end" [capacity]="slot.capacity" [booked]="slot.booked"
              [selected]="slot.start === cart.pickupStart()" (click)="cart.choosePickup(slot.start)"></button>
          }
        </div>

        @if (cart.changing()) {
          <div class="mt-6 rounded border border-rim bg-sunken px-3 py-2 text-sm leading-6" data-payment-kept>
            <p class="font-semibold">
              @if (cart.payment() === 'Wallet') { <ng-container i18n="@@ticket.pay.keptWallet">Paid from your wallet</ng-container> }
              @else { <ng-container i18n="@@ticket.pay.keptCounter">Paid at the counter when you pick it up</ng-container> }
            </p>
            @if (cart.payment() === 'Wallet') { <p class="text-fg-muted" data-payment-note>{{ changeNote() }}</p> }
          </div>
        } @else {
          <fieldset class="mt-6" data-pay-with>
            <legend class="text-sm font-semibold" i18n="@@ticket.pay.title">Pay with</legend>
            <div class="mt-2 divide-y divide-rim rounded border border-rim">
              <label class="flex min-h-tap cursor-pointer items-start gap-3 px-3 py-2 text-sm has-[:checked]:bg-sunken has-[:disabled]:cursor-not-allowed has-[:disabled]:text-fg-muted" data-pay="Wallet">
                <input type="radio" name="pay-with" value="Wallet" class="mt-0.5 accent-current" [checked]="cart.payment() === 'Wallet'"
                  [disabled]="walletShort() && cart.payment() !== 'Wallet'" (change)="cart.choosePayment('Wallet')" aria-describedby="pay-wallet-hint">
                <span class="min-w-0">
                  <span class="block font-semibold" i18n="@@ticket.pay.wallet">My wallet</span>
                  <span id="pay-wallet-hint" class="block text-sm" data-wallet-hint>{{ walletHint() }}</span>
                </span>
              </label>
              <label class="flex min-h-tap cursor-pointer items-start gap-3 px-3 py-2 text-sm has-[:checked]:bg-sunken" data-pay="AtCounter">
                <input type="radio" name="pay-with" value="AtCounter" class="mt-0.5 accent-current" [checked]="cart.payment() === 'AtCounter'"
                  (change)="cart.choosePayment('AtCounter')" aria-describedby="pay-counter-hint">
                <span class="min-w-0">
                  <span class="block font-semibold" i18n="@@ticket.pay.counter">At the counter</span>
                  <span id="pay-counter-hint" class="block text-sm" i18n="@@ticket.pay.counterHint">Pay in cash when you pick it up.</span>
                </span>
              </label>
            </div>
          </fieldset>
          <p class="mt-4 text-sm leading-6 text-fg-muted" data-order-rule i18n="@@ticket.orderRule">One order per day. You can change or cancel it in My orders until the cutoff.</p>
        }

        <div [class]="pinned() ? pinnedBar : ''" [attr.data-ticket-bar]="pinned() ? '' : null">
          <div [class]="pinned() ? 'mx-auto flex max-w-lg items-center gap-4 lg:block' : ''">
            <div [class]="pinned() ? 'flex min-w-0 flex-1 items-end justify-between gap-3 lg:mt-6' : 'mt-6 flex items-end justify-between'">
              @if (chosen(); as slot) {
                <p class="font-display font-bold leading-none" [class]="pinned() ? 'text-2xl sm:text-4xl' : 'text-4xl'">{{ slot.start.slice(0, 5) }}</p>
                <p class="text-right text-sm text-fg-muted" [class.pb-1]="!pinned()"><span class="whitespace-nowrap" i18n="@@ticket.until">until {{ slot.end.slice(0, 5) }}</span><br><span class="font-display text-base font-bold text-fg">{{ cart.total() | ron }}</span></p>
              } @else {
                <p class="text-sm font-semibold" i18n="@@ticket.allFull">Every pickup window is full</p>
              }
            </div>

            <button ccButton [size]="pinned() ? 'md' : 'lg'" (click)="checkout.emit()" [disabled]="closed() || placing() || !chosen() || payBlocked()"
              [class]="pinned() ? 'shrink-0 sm:h-tap-lg sm:px-6 sm:font-display sm:text-base sm:font-bold lg:mt-6 lg:w-full' : 'mt-6 w-full'">{{ actionText() }}</button>
          </div>
        </div>
      }
    </section>
  `,
  styles: `:host { display:block; }`
})
export class CartPanelComponent {
  readonly cart = inject(CartStore);
  private readonly wallet = inject(WalletStore);
  readonly slots = input<PickupSlot[]>([]);
  /** False on the ticket page, whose own heading already says "Your ticket" (the panel keeps it for screen readers). */
  readonly titled = input(true);
  private readonly clock = inject(CanteenClockStore);
  /** The ticket's menu day; empty before one is chosen. */
  readonly date = input<IsoDate>('');
  /** "Lunch today, Tue 24 Nov" or "Lunch on Wed 25 Nov", never "on Today"; "today" from the API's clock (D31). */
  readonly lunchLine = computed(() => {
    const date = this.date();
    if (!date) return $localize`:@@ticket.chooseDay:Choose a day`;
    const formatted = formatMenuDate(date);
    return date === this.clock.day()?.today
      ? $localize`:@@ticket.lunchToday:Lunch today, ${formatted}:date:`
      : $localize`:@@ticket.lunchOn:Lunch on ${formatted}:date:`;
  });
  /** The cutoff line (`orderDeadline`), empty before the canteen's clock loads. */
  readonly deadline = input('');
  readonly closed = input(false);
  readonly placing = input(false);
  /**
   * True on the ticket page: below 1024 px the chosen window, the total and Place pre-order are pinned in a bar above the
   * bottom bar, so the primary action stays in thumb reach however many windows the list holds; from 1024 px the bar
   * sits in the ticket as usual.
   */
  readonly pinned = input(false);
  readonly pinnedBar = 'fixed inset-x-0 bottom-[calc(4rem+env(safe-area-inset-bottom))] z-20 border-t border-rim bg-surface px-4 py-3 shadow-lift ' +
    'md:bottom-0 md:px-8 lg:static lg:border-0 lg:p-0 lg:shadow-none';
  readonly checkout = output<void>();
  /** The windows as this ticket sees them: a changed order's own place is free for it (`CartStore.slotsFor`). */
  readonly shownSlots = computed(() => this.cart.slotsFor(this.slots()));
  readonly chosen = computed(() => this.shownSlots().find(slot => slot.start === this.cart.pickupStart()) ?? null);
  readonly actionText = computed(() => this.cart.changing()
    ? (this.placing() ? $localize`:@@ticket.saving:Saving…` : $localize`:@@ticket.save:Save changes`)
    : (this.placing() ? $localize`:@@ticket.placing:Placing…` : $localize`:@@ticket.place:Place pre-order`));

  /** True when the wallet, as the API last said, cannot pay what saving the ticket takes (R33), or was not read. */
  readonly walletShort = computed(() => {
    const balance = this.wallet.balance();
    return balance === null || this.cart.due() > balance;
  });
  /**
   * The wallet pays and is known to hold too little: Place pre-order (or Save changes) waits. A balance that was not
   * read blocks nothing, and neither does a change that costs no more: the API decides (R33).
   */
  readonly payBlocked = computed(() => {
    const balance = this.wallet.balance();
    const due = this.cart.due();
    return this.cart.payment() === 'Wallet' && balance !== null && due > 0 && due > balance;
  });
  /** Under *My wallet*: the balance after the order, or why the wallet cannot pay. */
  readonly walletHint = computed(() => {
    const balance = this.wallet.balance();
    if (balance === null) {
      return this.wallet.failed()
        ? $localize`:@@ticket.pay.walletUnread:Your balance could not be loaded. Reload the page to try again.`
        : $localize`:@@ticket.pay.walletLoading:Loading your balance…`;
    }
    const held = this.ron(balance);
    if (this.walletShort()) return $localize`:@@ticket.pay.walletShort:It holds ${held}:balance:, not enough for this order. Top it up on the Wallet page or at the counter.`;
    const after = this.ron(roundCents(balance - this.cart.due()));
    return $localize`:@@ticket.pay.walletAfter:${after}:after: left after this order.`;
  });
  /** A change of a wallet order: the difference charged or refunded when it is saved (R33), and the balance after. */
  readonly changeNote = computed(() => {
    const due = this.cart.due();
    const balance = this.wallet.balance();
    if (balance === null) return this.walletHint();
    if (due > balance) {
      return $localize`:@@ticket.pay.changeShort:Your wallet holds ${this.ron(balance)}:balance:, not enough for the extra ${this.ron(due)}:due:. Top it up on the Wallet page or at the counter.`;
    }
    const after = this.ron(roundCents(balance - due));
    if (due > 0) return $localize`:@@ticket.pay.changeCharged:Saving charges ${this.ron(due)}:due: more: ${after}:after: left.`;
    if (due < 0) return $localize`:@@ticket.pay.changeRefunded:Saving gives ${this.ron(-due)}:due: back: ${after}:after: in your wallet.`;
    return $localize`:@@ticket.pay.changeSame:The total stays the same.`;
  });

  private readonly locale = inject(LOCALE_ID);
  private readonly focus = focusWhenRendered();

  private ron(amount: number): string {
    return formatRon(amount, this.locale);
  }

  /**
   * One portion less. The last portion takes the line and its buttons away, the pressed one too: the focus then goes to
   * the first line left, or to the ticket's heading when it is empty, instead of falling out of the ticket.
   */
  less(dishId: string): void {
    this.cart.decrement(dishId);
    this.focus(this.cart.items().length ? '[data-lines] button' : '#ticket-title', { ifLost: true });
  }

  oneLess(name: string): string {
    return $localize`:@@ticket.oneLess:One less ${name}:dish:`;
  }

  oneMore(name: string): string {
    return $localize`:@@ticket.oneMore:One more ${name}:dish:`;
  }

  fill(category: string): string {
    return FOOD_FILL[foodTone(category)];
  }
}
