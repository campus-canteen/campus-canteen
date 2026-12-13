import { Component, DestroyRef, LOCALE_ID, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { WalletsApiService } from '../../core/api/wallets-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { WalletMove } from '../../core/models/api.models';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { focusWhenRendered } from '../../shared/ui/focus';
import { formatRon } from '../../shared/ui/ron.pipe';

/** What the desk does: credit cash to a wallet (route 44) or hand its whole balance over (route 45). */
export type WalletDeskMode = 'topUp' | 'payOut';

/** Codes that belong under the email field. */
const EMAIL_CODES = ['Account.EmailRequired', 'Account.EmailInvalid'];
/** `Account.NotFound` at the counter: the app-wide message speaks to the person signing in. */
export const NO_STUDENT = $localize`:@@desk.noStudent:No student account has this email. Check it with the student.`;
export const AMOUNT_UNREADABLE = $localize`:@@desk.amountUnreadable:Enter the amount as a number, such as 20 or 12.50.`;

/**
 * The counter's cash desk for wallets (UC-33, UC-34, R34, D66), shown in a `cc-dialog`: the student's email and, for a
 * top-up, the amount in RON (a comma or a point for the decimals). The API finds the student, checks the range and
 * answers with the student's name and the balance after it, which the desk says, so staff can read it back to the
 * student; the fields then empty for the next one. A payout hands over the whole balance: the API says how much. An
 * email the API cannot match goes under the field, a range refusal under the amount, anything else in the banner.
 */
@Component({
  selector: 'cc-wallet-desk',
  imports: [FormsModule, ButtonComponent, FieldComponent, InputDirective],
  template: `
    <form class="mt-2 grid gap-4" (ngSubmit)="send()" [attr.data-wallet-desk]="mode()">
      <p class="text-sm leading-6 text-fg-muted">
        @if (mode() === 'topUp') { <ng-container i18n="@@desk.topUpHint">Take the cash first, then add it to the student’s wallet.</ng-container> }
        @else { <ng-container i18n="@@desk.payOutHint">Hands the student the whole balance in cash and leaves the wallet empty, as before an account is deleted.</ng-container> }
      </p>
      <cc-field label="Student’s email" i18n-label="@@desk.email" [error]="emailError()">
        <input ccInput type="email" name="email" autocomplete="off" spellcheck="false" [ngModel]="email()" (ngModelChange)="email.set($event); emailError.set('')">
      </cc-field>
      @if (mode() === 'topUp') {
        <cc-field label="Amount in RON" i18n-label="@@desk.amount" [error]="amountError()">
          <input ccInput type="text" inputmode="decimal" name="amount" autocomplete="off" class="font-display" [ngModel]="amount()" (ngModelChange)="amount.set($event); amountError.set('')">
        </cc-field>
      }
      <div aria-live="polite">
        @if (error()) { <p role="alert" class="rounded border border-danger/40 bg-danger-soft p-3 text-sm font-semibold text-danger">{{ error() }}</p> }
        @if (done()) { <p role="status" class="rounded border border-ok/40 bg-ok-soft p-3 text-sm font-semibold text-ok" data-desk-done>{{ done() }}</p> }
      </div>
      <div class="flex flex-wrap gap-3">
        <button ccButton type="submit" [variant]="mode() === 'payOut' ? 'danger' : 'primary'" [disabled]="busy() || !ready()" data-desk-send>
          @if (busy()) { <ng-container i18n="@@action.saving">Saving</ng-container> }
          @else if (mode() === 'topUp') { <ng-container i18n="@@desk.topUp">Top up</ng-container> }
          @else { <ng-container i18n="@@desk.payOutAll">Pay out the whole balance</ng-container> }
        </button>
        <button ccButton variant="quiet" type="button" (click)="closed.emit()" [disabled]="busy()" i18n="@@action.close">Close</button>
      </div>
    </form>
  `
})
export class WalletDeskComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly api = inject(WalletsApiService);
  private readonly locale = inject(LOCALE_ID);
  private readonly focus = focusWhenRendered();
  readonly mode = input.required<WalletDeskMode>();
  readonly closed = output<void>();
  readonly email = signal('');
  readonly amount = signal('');
  readonly busy = signal(false);
  readonly emailError = signal('');
  readonly amountError = signal('');
  readonly error = signal('');
  readonly done = signal('');
  readonly ready = computed(() => this.email().trim() !== '' && (this.mode() === 'payOut' || this.amount().trim() !== ''));

  send(): void {
    if (this.busy() || !this.ready()) return;
    const amount = this.mode() === 'topUp' ? readAmount(this.amount()) : null;
    if (this.mode() === 'topUp' && amount === null) {
      this.amountError.set(AMOUNT_UNREADABLE);
      return;
    }
    this.busy.set(true);
    this.emailError.set('');
    this.amountError.set('');
    this.error.set('');
    this.done.set('');
    const email = this.email().trim();
    const request = amount === null ? this.api.payOut({ email }) : this.api.topUp({ email, amount });
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: move => {
        this.busy.set(false);
        this.done.set(this.said(move));
        this.email.set('');
        this.amount.set('');
        this.focus('input[name=email]', { ifLost: true });
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.refused(error);
      }
    });
  }

  /** What staff read back: the student's name, the money and the balance after it. */
  private said(move: WalletMove): string {
    const name = move.name;
    const amount = formatRon(move.amount, this.locale);
    const balance = formatRon(move.balance, this.locale);
    return this.mode() === 'topUp'
      ? $localize`:@@desk.toppedUp:${name}:name:: ${amount}:amount: added. The wallet now holds ${balance}:balance:.`
      : $localize`:@@desk.paidOut:Hand ${amount}:amount: to ${name}:name:. The wallet is now empty.`;
  }

  private refused(error: unknown): void {
    const code = problemCode(error);
    const fallback = this.mode() === 'topUp'
      ? $localize`:@@desk.topUpFailed:The top-up could not be saved. No money was added.`
      : $localize`:@@desk.payOutFailed:The payout could not be saved. Hand over no money.`;
    if (code === 'Account.NotFound') this.emailError.set(NO_STUDENT);
    else if (EMAIL_CODES.includes(code)) this.emailError.set(problemMessage(error, fallback));
    else if (code === 'Wallet.InvalidTopUp') this.amountError.set(problemMessage(error, fallback));
    else this.error.set(problemMessage(error, fallback));
  }
}

/** "12,50", "12.50" or " 20 " as a number; null when it is not one. The API checks the range and the decimals (R34). */
export function readAmount(text: string): number | null {
  const normalised = text.trim().replace(',', '.');
  if (!/^\d+(\.\d+)?$/.test(normalised)) return null;
  return Number(normalised);
}
