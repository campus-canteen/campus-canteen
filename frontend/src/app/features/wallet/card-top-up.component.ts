import { Component, DestroyRef, InjectionToken, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { switchMap } from 'rxjs';
import { WalletsApiService } from '../../core/api/wallets-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { CartStore } from '../../core/state/cart.store';
import { AMOUNT_UNREADABLE, readAmount } from '../../shared/ui/amount';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';

/** Leaves the app for another page; a token so specs can see where to without leaving. */
export const LEAVE_FOR = new InjectionToken<(url: string) => void>('LEAVE_FOR', { providedIn: 'root', factory: () => url => location.assign(url) });

/**
 * The card top-up on the *Wallet* page (UC-35, R35, D67): an amount in RON, then the browser leaves for the checkout page
 * the API opened (route 46), where the card is typed; the app never asks for one. Leaving ends the app, so a cart change
 * still waiting is saved first. The API decides the range: its refusal goes under the field, anything else in the banner.
 */
@Component({
  selector: 'cc-card-top-up',
  imports: [FormsModule, ButtonComponent, FieldComponent, InputDirective],
  template: `
    <section class="mt-6 rounded-lg border border-rim bg-surface p-6" aria-labelledby="card-title">
      <h2 id="card-title" class="font-display text-section font-bold text-fg" i18n="@@card.title">Top up by card</h2>
      <p class="mt-2 max-w-prose text-sm leading-6 text-fg-muted" i18n="@@card.hint">You pay on Stripe’s own page, so the canteen never sees your card. This is a test mode: only test cards work, and no real money moves.</p>
      <form class="mt-4 grid max-w-sm gap-4" (ngSubmit)="pay()">
        <cc-field label="Amount in RON" i18n-label="@@desk.amount" [error]="amountError()">
          <input ccInput type="text" inputmode="decimal" name="amount" autocomplete="off" class="font-display" [ngModel]="amount()" (ngModelChange)="amount.set($event); amountError.set('')">
        </cc-field>
        <div aria-live="polite">
          @if (error()) { <p role="alert" class="rounded border border-danger/40 bg-danger-soft p-3 text-sm font-semibold text-danger">{{ error() }}</p> }
        </div>
        <button ccButton type="submit" class="justify-self-start" [disabled]="busy() || !ready()" data-card-pay>
          @if (busy()) { <ng-container i18n="@@card.opening">Opening the payment page</ng-container> }
          @else { <ng-container i18n="@@card.pay">Continue to payment</ng-container> }
        </button>
      </form>
    </section>
  `,
  // Back from the payment page, the browser may show this page as it was left: the button must work again.
  host: { '(window:pageshow)': 'busy.set(false)' }
})
export class CardTopUpComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly api = inject(WalletsApiService);
  private readonly cart = inject(CartStore);
  private readonly leaveFor = inject(LEAVE_FOR);
  readonly amount = signal('');
  readonly busy = signal(false);
  readonly amountError = signal('');
  readonly error = signal('');
  readonly ready = computed(() => this.amount().trim() !== '');

  pay(): void {
    if (this.busy() || !this.ready()) return;
    const amount = readAmount(this.amount());
    if (amount === null) {
      this.amountError.set(AMOUNT_UNREADABLE);
      return;
    }
    this.busy.set(true);
    this.amountError.set('');
    this.error.set('');
    this.cart.saveNow().pipe(switchMap(() => this.api.startCardTopUp({ amount })), takeUntilDestroyed(this.destroyRef)).subscribe({
      next: ({ checkoutUrl }) => this.leaveFor(checkoutUrl),
      error: (error: unknown) => {
        this.busy.set(false);
        const message = problemMessage(error, $localize`:@@card.failed:The payment page could not be opened. Nothing was paid.`);
        if (problemCode(error) === 'Wallet.InvalidTopUp') this.amountError.set(message);
        else this.error.set(message);
      }
    });
  }
}
