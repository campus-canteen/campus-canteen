import { Component, DestroyRef, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AccountsApiService } from '../../core/api/accounts-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { SessionStore } from '../../core/state/session.store';
import { ButtonComponent } from '../../shared/ui/button.component';
import { DialogComponent } from '../../shared/ui/dialog.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { RevealButtonComponent, SecretInputDirective } from '../../shared/ui/reveal.component';

/**
 * *Delete my account* (D68, R37, route 52): a dialog asks for the current password. The API refuses while an order is
 * still to collect (`Account.HasOrderToCollect`, with a link to My orders) or the wallet holds money
 * (`Account.WalletNotEmpty`): both said in the dialog, which stays open. A wrong password goes under its field. Once
 * deleted, the session is forgotten here (the API cleared the cookie) and the student sign-in page says so.
 */
@Component({
  selector: 'cc-delete-account',
  imports: [FormsModule, RouterLink, ButtonComponent, DialogComponent, FieldComponent, InputDirective, RevealButtonComponent, SecretInputDirective],
  template: `
    <button ccButton variant="danger" type="button" (click)="openDialog()" aria-haspopup="dialog" data-open-delete i18n="@@me.delete.open">Delete my account</button>
    <cc-dialog heading="Delete my account" i18n-heading="@@me.delete.open" [open]="open()" (closed)="close()">
      <form (ngSubmit)="remove()" novalidate class="mt-4 grid gap-5" data-delete-account>
        <p class="text-sm text-fg-muted" i18n="@@me.delete.lede">Your account goes for good, and you are signed out. Your past orders and ratings stay in the canteen’s records without your name.</p>
        <div aria-live="polite">
          @if (error()) {
            <div role="alert" class="rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">
              <p>{{ error() }}</p>
              @if (code() === 'Account.HasOrderToCollect') {
                <a routerLink="/orders" class="mt-1 flex min-h-tap w-fit items-center underline underline-offset-2" i18n="@@nav.myOrders">My orders</a>
              }
            </div>
          }
        </div>
        <input type="email" name="username" autocomplete="username" [value]="email()" readonly hidden tabindex="-1" aria-hidden="true">
        <cc-field label="Current password" i18n-label="@@field.currentPassword" [error]="passwordError()">
          <input ccInput ccSecret #secret="ccSecret" type="password" name="current-password" autocomplete="current-password" spellcheck="false"
            [ngModel]="password()" (ngModelChange)="password.set($event); passwordError.set('')">
          <button ccReveal [secret]="secret"></button>
        </cc-field>
        <div class="flex flex-wrap gap-3">
          <button ccButton variant="danger" type="submit" [disabled]="busy() || password() === ''" data-confirm-delete>
            @if (busy()) { <ng-container i18n="@@me.delete.deleting">Deleting</ng-container> } @else { <ng-container i18n="@@me.delete.confirm">Delete for good</ng-container> }
          </button>
          <button ccButton variant="quiet" type="button" (click)="close()" [disabled]="busy()" i18n="@@action.keep">Keep</button>
        </div>
      </form>
    </cc-dialog>
  `,
  host: { class: 'block' }
})
export class DeleteAccountComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly accounts = inject(AccountsApiService);
  private readonly session = inject(SessionStore);
  private readonly router = inject(Router);
  /** The account's email, for the password manager's hidden username field (never sent). */
  readonly email = input('');
  readonly open = signal(false);
  readonly password = signal('');
  readonly busy = signal(false);
  readonly passwordError = signal('');
  readonly error = signal('');
  readonly code = signal('');

  openDialog(): void {
    this.password.set('');
    this.passwordError.set('');
    this.error.set('');
    this.code.set('');
    this.open.set(true);
  }

  close(): void {
    if (!this.busy()) this.open.set(false);
  }

  remove(): void {
    if (this.busy() || this.password() === '') return;
    this.busy.set(true);
    this.error.set('');
    this.code.set('');
    this.accounts.deleteMyAccount({ password: this.password() }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.session.ended();
        void this.router.navigateByUrl('/sign-in?reason=deleted');
      },
      error: (error: unknown) => {
        this.busy.set(false);
        const code = problemCode(error);
        const message = problemMessage(error, $localize`:@@me.delete.failed:Your account could not be deleted. Try again.`);
        if (code === 'Account.CurrentPasswordWrong') this.passwordError.set(message);
        else {
          this.code.set(code);
          this.error.set(message);
        }
      }
    });
  }
}
