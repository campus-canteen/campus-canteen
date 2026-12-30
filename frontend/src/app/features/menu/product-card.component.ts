import { Component, computed, input, output } from '@angular/core';
import { Product } from '../../core/models/api.models';
import { IconComponent } from '../../shared/icon.component';
import { PanComponent } from '../../shared/ui/pan.component';
import { ButtonComponent } from '../../shared/ui/button.component';

/**
 * One dish of the chosen menu day: a pan on the serving line (D43) with its add button. Portions left, "sold out" and
 * the share one order may hold are hints from the API's numbers (R4, R29); the API decides. While a placed order is
 * changed, `ownPortions` are the ones it already holds: the student may keep them, so they count on top of the portions
 * left. A sold-out dish on a day still open offers its waitlist (D70, R41): pressed, the student is told when portions come
 * back; nothing is held, which the note under it says. The star beside the button (R43) stars or unstars the dish at
 * once; it stays in place while its request runs (`aria-disabled`), so the focus stays on it.
 */
@Component({
  selector: 'cc-product-card',
  imports: [IconComponent, PanComponent, ButtonComponent],
  template: `
    <cc-pan #pan [name]="product().name" [category]="product().category" [price]="product().price" [left]="portionsLeft()" [total]="portionsTotal()"
      [description]="product().description" [allergens]="product().allergens">
      <!-- One child of the pan: the empty live region would add the pan's gap under the buttons. -->
      <div><div class="flex gap-2">
        <button ccButton [variant]="canAdd() ? 'primary' : 'secondary'" (click)="add.emit()" [disabled]="!canAdd()" [attr.aria-describedby]="pan.nameId" class="min-w-0 flex-1" data-add>
          @if (canAdd()) {<cc-icon name="plus"></cc-icon>}{{ buttonText() }}
        </button>
        <button ccButton variant="secondary" type="button" class="w-tap shrink-0 !px-0" [attr.aria-pressed]="starred()" [attr.aria-disabled]="starBusy() || null"
          [attr.aria-describedby]="pan.nameId" (click)="star()" data-star>
          <cc-icon [name]="starred() ? 'star-filled' : 'star'"></cc-icon><span class="sr-only" i18n="@@dish.favourite">Favourite</span>
        </button>
      </div>
      <div aria-live="polite">
        @if (starError()) { <p role="alert" class="mt-2 text-sm font-semibold text-danger" data-star-error>{{ starError() }}</p> }
      </div></div>
      @if (canWait()) {
        <button ccButton [variant]="waiting() ? 'primary' : 'secondary'" type="button" class="mt-2 w-full" [attr.aria-pressed]="waiting()" [attr.aria-disabled]="waitBusy() || null"
          [attr.aria-describedby]="pan.nameId + ' ' + pan.nameId + '-wait'" (click)="wait()" data-wait>
          <cc-icon name="bell"></cc-icon><span i18n="@@dish.notifyMe">Tell me when it’s back</span>
        </button>
        <p [id]="pan.nameId + '-wait'" class="mt-2 text-sm leading-6 text-fg-muted" data-wait-note>
          @if (waiting()) {
            <ng-container i18n="@@dish.waiting">You are on the list. No portion is held for you: the first to order gets it.</ng-container>
          } @else {
            <ng-container i18n="@@dish.waitNote">No portion is held for you: the first to order gets it.</ng-container>
          }
        </p>
        <div aria-live="polite">
          @if (waitError()) { <p role="alert" class="mt-2 text-sm font-semibold text-danger" data-wait-error>{{ waitError() }}</p> }
        </div>
      }
    </cc-pan>
  `,
  host: { class: 'block h-full' }
})
export class ProductCardComponent {
  readonly product = input.required<Product>();
  readonly portionsLeft = input.required<number>();
  readonly portionsTotal = input.required<number>();
  /** The most one order may hold of this dish (R29), from the API. */
  readonly maxPerOrder = input.required<number>();
  readonly inCart = input(0);
  readonly ownPortions = input(0);
  readonly closed = input(false);
  readonly add = output<void>();
  /** Whether the student waits for this sold-out dish (R41), from the API's list for the day. */
  readonly waiting = input(false);
  /** True while joining or leaving is on its way: the button stays in place, `aria-disabled`, and ignores presses. */
  readonly waitBusy = input(false);
  readonly waitError = input('');
  readonly toggleWait = output<void>();
  /** Whether the student starred this dish (R43), from the API's list. */
  readonly starred = input(false);
  /** True while starring or unstarring is on its way: the star stays in place, `aria-disabled`, and ignores presses. */
  readonly starBusy = input(false);
  readonly starError = input('');
  readonly toggleStar = output<void>();
  private readonly available = computed(() => this.portionsLeft() + this.ownPortions());
  /** A hint: sold out, on a day still open; the API decides (`Waitlist.NotSoldOut`, `Order.OrdersClosed`). */
  readonly canWait = computed(() => !this.closed() && this.available() <= 0);
  readonly canAdd = computed(() => !this.closed() && this.inCart() < Math.min(this.maxPerOrder(), this.available()));
  readonly buttonText = computed(() => {
    const max = this.maxPerOrder();
    if (this.closed()) return $localize`:@@dish.orderingClosed:Ordering closed`;
    if (this.canAdd()) return $localize`:@@dish.addToCart:Add to cart`;
    if (this.inCart() >= max && max < this.available()) return $localize`:@@dish.atMostPerOrder:At most ${max}:max: per order`;
    return this.inCart() > 0 ? $localize`:@@dish.allInCart:All portions in your cart` : $localize`:@@dish.soldOut:Sold out`;
  });

  star(): void {
    if (!this.starBusy()) this.toggleStar.emit();
  }

  wait(): void {
    if (!this.waitBusy()) this.toggleWait.emit();
  }
}
