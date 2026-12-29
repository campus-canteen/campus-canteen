import { Component, DestroyRef, computed, inject, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { AccountsApiService } from '../../core/api/accounts-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { SessionStore } from '../../core/state/session.store';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { PASSWORDS_DIFFER, REMEMBER_PASSWORD } from '../../shared/ui/passwords';
import { RevealButtonComponent, SecretInputDirective } from '../../shared/ui/reveal.component';

type Field = 'current' | 'password' | 'confirm';

/**
 * The signed-in account changes its own password (R26, route 39): the current one, the new one twice. The new one's
 * length is the API's to check (R15, its own words under *New password*), the current one too
 * (`Account.CurrentPasswordWrong` under *Current password*); *Confirm password* is the form's check. On success the API
 * ends every other session of the account and gives this one a new cookie, so nothing changes on the page but the
 * message. A hidden, read-only username field carries the account's email for password managers (it is never sent),
 * and the new password is handed to the browser's password manager (`REMEMBER_PASSWORD`).
 * The student's Me shows it as a section; staff and the administrator open it in a dialog from the rail's account card.
 */
@Component({
  selector: 'cc-change-password',
  imports: [FormsModule, ButtonComponent, FieldComponent, InputDirective, RevealButtonComponent, SecretInputDirective],
  template: `
    <form (ngSubmit)="submit()" novalidate class="grid gap-5" data-change-password>
      <div aria-live="polite" class="empty:-mb-5">
        @if (error()) {
          <p role="alert" class="rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</p>
        } @else if (done()) {
          <p role="status" class="rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok" i18n="@@password.changed">Your password is changed. Every other device signed in with it is signed out.</p>
        }
      </div>
      <input type="email" name="username" autocomplete="username" [value]="email()" readonly hidden tabindex="-1" aria-hidden="true">
      <cc-field label="Current password" i18n-label="@@field.currentPassword" [error]="fieldError().current ?? ''">
        <input ccInput ccSecret #current="ccSecret" type="password" name="current-password" autocomplete="current-password" [ngModel]="currentPassword()" (ngModelChange)="currentPassword.set($event)">
        <button ccReveal [secret]="current"></button>
      </cc-field>
      <cc-field label="New password" i18n-label="@@field.newPassword" hint="8 characters or more. A short phrase is easy to remember." i18n-hint="@@register.passwordHint" [error]="fieldError().password ?? ''">
        <input ccInput ccSecret #secret="ccSecret" type="password" name="new-password" autocomplete="new-password" [ngModel]="newPassword()" (ngModelChange)="newPassword.set($event); clearMismatch()">
        <button ccReveal [secret]="secret"></button>
      </cc-field>
      <cc-field label="Confirm password" i18n-label="@@field.confirmPassword" [error]="fieldError().confirm ?? ''">
        <input ccInput ccSecret #confirmSecret="ccSecret" type="password" name="confirm-password" autocomplete="new-password" [ngModel]="confirm()" (ngModelChange)="confirm.set($event); clearMismatch()">
        <button ccReveal [secret]="confirmSecret"></button>
      </cc-field>
      <div>
        <button ccButton type="submit" [disabled]="busy() || !complete()">@if (busy()) {<ng-container i18n="@@password.changing">Changing the password</ng-container>} @else {<ng-container i18n="@@password.change">Change password</ng-container>}</button>
      </div>
    </form>
  `,
  host: { class: 'block' }
})
export class ChangePasswordComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly accounts = inject(AccountsApiService);
  private readonly session = inject(SessionStore);
  private readonly rememberPassword = inject(REMEMBER_PASSWORD);
  /** After the API accepted the new password. */
  readonly changed = output<void>();

  readonly email = computed(() => this.session.account()?.email ?? '');
  readonly currentPassword = signal('');
  readonly newPassword = signal('');
  readonly confirm = signal('');
  readonly busy = signal(false);
  readonly done = signal(false);
  readonly error = signal('');
  readonly fieldError = signal<Partial<Record<Field, string>>>({});
  readonly complete = computed(() => this.currentPassword() !== '' && this.newPassword() !== '');

  submit(): void {
    if (this.busy() || !this.complete()) return;
    this.done.set(false);
    this.error.set('');
    if (this.confirm() !== this.newPassword()) {
      this.fieldError.set({ confirm: PASSWORDS_DIFFER });
      return;
    }
    this.busy.set(true);
    this.fieldError.set({});
    this.accounts.changePassword({ currentPassword: this.currentPassword(), newPassword: this.newPassword() }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.rememberPassword(this.email(), this.newPassword());
        this.busy.set(false);
        this.currentPassword.set('');
        this.newPassword.set('');
        this.confirm.set('');
        this.done.set(true);
        this.changed.emit();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        const code = problemCode(error);
        const message = problemMessage(error, $localize`:@@password.changeFailed:The password could not be changed. Try again.`);
        if (code === 'Account.CurrentPasswordWrong') this.fieldError.set({ current: message });
        else if (code.startsWith('Account.Password')) this.fieldError.set({ password: message });
        else this.error.set(message);
      }
    });
  }

  /** A change to either new password takes the mismatch away until the next submit. */
  clearMismatch(): void {
    if (this.fieldError().confirm) this.fieldError.update(errors => ({ ...errors, confirm: undefined }));
  }
}
