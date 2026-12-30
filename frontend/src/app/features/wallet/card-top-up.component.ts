import { Component, DestroyRef, LOCALE_ID, computed, inject, output, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { WalletsApiService } from '../../core/api/wallets-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { CardCheckout } from '../../core/models/api.models';
import { AMOUNT_UNREADABLE, readAmount } from '../../shared/ui/amount';
import { ButtonComponent } from '../../shared/ui/button.component';
import { ChipComponent } from '../../shared/ui/chip.component';
import { DialogComponent } from '../../shared/ui/dialog.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { formatRon } from '../../shared/ui/ron.pipe';
import { CardPaymentComponent } from './card-payment.component';

/** The amounts one press away; any other is typed. */
const PRESETS = [20, 50, 100];

/**
 * The card top-up in the *Wallet* page's panel (UC-35, R35, D67, D81): an amount in RON, chosen or typed, then a dialog
 * with the payment (`cc-card-payment`) for the checkout the API opened (route 46). The API decides the range: its refusal
 * goes under the field, anything else in the banner. `closed` says how the dialog ended: `paid`, `unsure` when it was
 * closed while the payment was on its way, `left` when nothing was sent.
 */
@Component({
  selector: 'cc-card-top-up',
  imports: [FormsModule, ButtonComponent, ChipComponent, DialogComponent, FieldComponent, InputDirective, CardPaymentComponent],
  template: `
    <section aria-labelledby="card-title">
      <h2 id="card-title" class="font-display text-section font-bold text-fg" i18n="@@card.title">Top up by card</h2>
      <form class="mt-3 grid gap-3" (ngSubmit)="start()">
        <div role="group" class="flex flex-wrap gap-2" aria-label="Common amounts" i18n-aria-label="@@card.presets">
          @for (preset of presets; track preset) {
            <button ccChip type="button" class="grow justify-center font-display" [pressed]="chosen() === preset" (click)="choose(preset)" [attr.data-preset]="preset">{{ preset }}&nbsp;RON</button>
          }
        </div>
        <cc-field label="Amount in RON" i18n-label="@@desk.amount" [error]="amountError()">
          <input ccInput type="text" inputmode="decimal" name="amount" autocomplete="off" class="font-display" [ngModel]="amount()" (ngModelChange)="amount.set($event); amountError.set('')">
        </cc-field>
        <div aria-live="polite">
          @if (error()) { <p role="alert" class="rounded border border-danger/40 bg-danger-soft p-3 text-sm font-semibold text-danger">{{ error() }}</p> }
        </div>
        <button ccButton type="submit" [disabled]="busy() || !ready()" data-card-pay>
          @if (busy()) { <ng-container i18n="@@card.opening">Opening the payment</ng-container> }
          @else { <ng-container i18n="@@card.pay">Continue to payment</ng-container> }
        </button>
      </form>
      <p class="mt-3 text-sm leading-6 text-fg-muted" i18n="@@card.hint">Test mode: only test cards work, and no real money moves.</p>
    </section>

    <cc-dialog [open]="checkout() !== null" [heading]="heading()" (closed)="close()">
      @if (checkout(); as open) {
        <cc-card-payment [checkout]="open.checkout" [amount]="open.amount" (paid)="finish('paid')" />
      }
    </cc-dialog>
  `
})
export class CardTopUpComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly api = inject(WalletsApiService);
  private readonly locale = inject(LOCALE_ID);
  private readonly payment = viewChild(CardPaymentComponent);
  readonly presets = PRESETS;
  readonly started = output<void>();
  readonly closed = output<'paid' | 'unsure' | 'left'>();
  readonly amount = signal('');
  readonly busy = signal(false);
  readonly amountError = signal('');
  readonly error = signal('');
  readonly checkout = signal<{ checkout: CardCheckout; amount: number } | null>(null);
  readonly chosen = computed(() => readAmount(this.amount()));
  readonly ready = computed(() => this.amount().trim() !== '');
  readonly heading = computed(() => {
    const amount = formatRon(this.checkout()?.amount ?? 0, this.locale);
    return $localize`:@@card.heading:Top up ${amount}:amount:`;
  });

  choose(preset: number): void {
    this.amount.set(String(preset));
    this.amountError.set('');
  }

  start(): void {
    if (this.busy() || !this.ready()) return;
    const amount = this.chosen();
    if (amount === null) {
      this.amountError.set(AMOUNT_UNREADABLE);
      return;
    }
    this.busy.set(true);
    this.amountError.set('');
    this.error.set('');
    this.started.emit();
    this.api.startCardTopUp({ amount }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: checkout => {
        this.busy.set(false);
        this.checkout.set({ checkout, amount });
      },
      error: (error: unknown) => {
        this.busy.set(false);
        const message = problemMessage(error, $localize`:@@card.failed:The payment could not be opened. Nothing was paid.`);
        if (problemCode(error) === 'Wallet.InvalidTopUp') this.amountError.set(message);
        else this.error.set(message);
      }
    });
  }

  close(): void {
    this.finish(this.payment()?.state() === 'paying' ? 'unsure' : 'left');
  }

  finish(outcome: 'paid' | 'unsure' | 'left'): void {
    this.checkout.set(null);
    if (outcome === 'paid') this.amount.set('');
    this.closed.emit(outcome);
  }
}
