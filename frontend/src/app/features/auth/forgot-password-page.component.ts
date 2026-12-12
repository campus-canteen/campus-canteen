import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AccountsApiService } from '../../core/api/accounts-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { SIGN_IN_PATH } from '../../core/auth/access';
import { activeLanguage } from '../../core/state/language.store';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { focusWhenRendered } from '../../shared/ui/focus';
import { PASSWORDS_DIFFER, REMEMBER_PASSWORD } from '../../shared/ui/passwords';
import { RevealButtonComponent, SecretInputDirective } from '../../shared/ui/reveal.component';
import { AuthFrameComponent } from './auth-frame.component';

type Field = 'email' | 'code' | 'password' | 'confirm';
/** The page's two steps (R25): the email, then the emailed code with the new password. */
export type ForgotStep = 'email' | 'code';

/** The fields each step shows: an error for a field the step does not show goes to the banner. */
const FIELDS_OF: Record<ForgotStep, readonly Field[]> = { email: ['email'], code: ['code', 'password', 'confirm'] };

/**
 * `Account.CodeWrong` is also the API's answer for an email with no student account or no reset waiting (R25), so on
 * this page it names the email as well as the code.
 */
const CODE_WRONG = $localize`:@@forgot.codeWrong:That code does not work for this email. Check the email and the newest code from CampusCanteen.`;

function fieldOf(code: string): Field | null {
  if (code.startsWith('Account.Email')) return 'email';
  if (code.startsWith('Account.Password')) return 'password';
  if (code.startsWith('Account.Code')) return 'code';
  return null;
}

/**
 * A student who forgot the password (R25, D58): the email first (`POST /accounts/password/reset/code`, in the page's
 * language), whose 202 never says whether the email has an account, so the page says only that a code is on its way if
 * it does; then the code and the new password twice (`POST /accounts/password/reset`), which leads to the student
 * sign-in page with `?reason=reset`: resetting does not sign in. A hidden, read-only username field carries the email
 * for password managers, and the new password is handed to the browser's password manager (`REMEMBER_PASSWORD`). Staff passwords are the administrator's (R26), which the page says.
 */
@Component({
  selector: 'cc-forgot-password-page',
  imports: [FormsModule, RouterLink, AuthFrameComponent, ButtonComponent, FieldComponent, InputDirective, RevealButtonComponent, SecretInputDirective],
  template: `
    <cc-auth-frame>
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl">@if (step() === 'email') {<ng-container i18n="@@forgot.heading">Forgot your password?</ng-container>} @else {<ng-container i18n="@@register.checkEmail">Check your email</ng-container>}</h1>
      @if (step() === 'email') {
        <p class="mt-2 text-base text-fg-muted" i18n="@@forgot.lede">Enter the email you signed up with. We send a 6-digit code to set a new password. Canteen staff ask the administrator instead.</p>
      } @else {
        <p class="mt-2 text-base text-fg-muted" data-sent-to i18n="@@forgot.sentTo">If <strong class="break-words font-semibold text-fg">{{ sentTo() }}</strong> has a student account, a 6-digit code is on its way to it.</p>
        <p class="mt-1 text-sm text-fg-muted" data-spam-hint i18n="@@forgot.spamHint">Not there after a minute? Look in your spam or junk folder, then send a new code.</p>
      }

      @if (step() === 'email') {
        <form (ngSubmit)="sendCode()" novalidate class="mt-8 grid gap-5 rounded-lg border border-rim bg-surface p-4 md:p-6">
          @if (error()) {
            <div role="alert" class="rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold leading-6 text-danger">{{ error() }}</div>
          }
          <cc-field label="Email" i18n-label="@@field.email" [error]="fieldError().email ?? ''">
            <input ccInput type="email" name="email" autocomplete="email" spellcheck="false" [(ngModel)]="email">
          </cc-field>
          <button ccButton size="lg" type="submit" [disabled]="busy() || email().trim() === ''">@if (busy()) {<ng-container i18n="@@register.sending">Sending the code</ng-container>} @else {<ng-container i18n="@@register.sendCode">Send code</ng-container>}</button>
        </form>
      } @else {
        <form (ngSubmit)="reset()" novalidate class="mt-8 grid gap-5 rounded-lg border border-rim bg-surface p-4 md:p-6">
          @if (error()) {
            <div role="alert" class="rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold leading-6 text-danger">{{ error() }}</div>
          } @else if (notice()) {
            <div role="status" class="rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold leading-6 text-ok">{{ notice() }}</div>
          }
          <input type="email" name="username" autocomplete="username" [value]="sentTo()" readonly hidden tabindex="-1" aria-hidden="true">
          <cc-field label="Code" i18n-label="@@field.code" hint="6 digits, from the email." i18n-hint="@@forgot.codeHint" [error]="fieldError().code ?? ''">
            <input ccInput name="code" class="font-display text-lg tracking-widest" inputmode="numeric" autocomplete="one-time-code" maxlength="6" spellcheck="false" [ngModel]="code()" (ngModelChange)="code.set($event)">
          </cc-field>
          <cc-field label="New password" i18n-label="@@field.newPassword" hint="8 characters or more. A short phrase is easy to remember." i18n-hint="@@register.passwordHint" [error]="fieldError().password ?? ''">
            <input ccInput ccSecret #secret="ccSecret" type="password" name="new-password" autocomplete="new-password" [ngModel]="password()" (ngModelChange)="password.set($event); clearMismatch()">
            <button ccReveal [secret]="secret"></button>
          </cc-field>
          <cc-field label="Confirm password" i18n-label="@@field.confirmPassword" [error]="fieldError().confirm ?? ''">
            <input ccInput ccSecret #confirmSecret="ccSecret" type="password" name="confirm-password" autocomplete="new-password" [ngModel]="confirm()" (ngModelChange)="confirm.set($event); clearMismatch()">
            <button ccReveal [secret]="confirmSecret"></button>
          </cc-field>
          <button ccButton size="lg" type="submit" [disabled]="busy() || !complete()">@if (busy()) {<ng-container i18n="@@forgot.setting">Setting the password</ng-container>} @else {<ng-container i18n="@@forgot.set">Set new password</ng-container>}</button>
          <div class="flex flex-wrap gap-3">
            <button ccButton variant="secondary" type="button" (click)="resend()" [disabled]="busy()" i18n="@@register.resend">Send a new code</button>
            <button ccButton variant="quiet" type="button" (click)="changeEmail()" [disabled]="busy()" i18n="@@forgot.changeEmail">Change email</button>
          </div>
        </form>
      }

      <p class="mt-6 text-sm text-fg-muted" i18n="@@forgot.remembered">Remembered it? <a [routerLink]="signInPath" class="font-semibold text-fg underline underline-offset-2">Sign in</a></p>
    </cc-auth-frame>
  `
})
export class ForgotPasswordPageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly accounts = inject(AccountsApiService);
  private readonly router = inject(Router);
  private readonly rememberPassword = inject(REMEMBER_PASSWORD);
  readonly signInPath = SIGN_IN_PATH.student;
  private readonly focus = focusWhenRendered();

  readonly step = signal<ForgotStep>('email');
  readonly email = signal('');
  /** The email the code was asked for, as typed (route 37 answers with no body). */
  readonly sentTo = signal('');
  readonly code = signal('');
  readonly password = signal('');
  readonly confirm = signal('');
  readonly busy = signal(false);
  readonly error = signal('');
  readonly notice = signal('');
  readonly fieldError = signal<Partial<Record<Field, string>>>({});
  readonly complete = computed(() => this.code().trim() !== '' && this.password() !== '');

  /** Step 1: asks the API for a code; its answer is the same whether or not the email has an account. */
  sendCode(): void {
    if (this.busy() || this.email().trim() === '') return;
    this.send(this.email().trim(), '');
  }

  /** Step 2: a new code to the same email; the API sends none while the last one is too recent (R25). */
  resend(): void {
    if (this.busy()) return;
    this.send(this.sentTo(), $localize`:@@forgot.resent:If the email has a student account, a new code is on its way. Only the newest code works.`);
  }

  /** Step 2: the code sets the new password; the student then signs in with it. */
  reset(): void {
    if (this.busy() || !this.complete()) return;
    this.error.set('');
    this.notice.set('');
    if (this.confirm() !== this.password()) {
      this.fieldError.set({ confirm: PASSWORDS_DIFFER });
      return;
    }
    this.start();
    this.accounts.resetPassword({ email: this.sentTo(), code: this.code().trim(), newPassword: this.password() }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.rememberPassword(this.sentTo(), this.password());
        void this.router.navigate([this.signInPath], { queryParams: { reason: 'reset' } });
      },
      error: (error: unknown) => this.fail(error, $localize`:@@forgot.resetFailed:The password could not be set. Try again.`)
    });
  }

  /** Back to the email, as typed. */
  changeEmail(): void {
    this.show('email');
    this.code.set('');
    this.notice.set('');
    this.error.set('');
    this.fieldError.set({});
  }

  /** A change to either password takes the mismatch away until the next submit. */
  clearMismatch(): void {
    if (this.fieldError().confirm) this.fieldError.update(errors => ({ ...errors, confirm: undefined }));
  }

  private send(email: string, notice: string): void {
    this.start();
    this.accounts.sendPasswordResetCode({ email, language: activeLanguage() }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.busy.set(false);
        this.sentTo.set(email);
        this.code.set('');
        this.notice.set(notice);
        this.show('code');
      },
      error: (error: unknown) => this.fail(error, $localize`:@@register.sendFailed:The code could not be sent. Try again.`)
    });
  }

  /** Shows a step and moves the focus to the heading, which now says it (as the register page does); a resend moves nothing. */
  private show(step: ForgotStep): void {
    if (this.step() === step) return;
    this.step.set(step);
    this.focus('h1');
  }

  private start(): void {
    this.busy.set(true);
    this.error.set('');
    this.notice.set('');
    this.fieldError.set({});
  }

  /** The API's refusal under its field when this step shows it, else in the banner. */
  private fail(error: unknown, fallback: string): void {
    this.busy.set(false);
    const code = problemCode(error);
    const message = code === 'Account.CodeWrong' ? CODE_WRONG : problemMessage(error, fallback);
    const field = fieldOf(code);
    if (field && FIELDS_OF[this.step()].includes(field)) this.fieldError.set({ [field]: message });
    else this.error.set(message);
  }
}
