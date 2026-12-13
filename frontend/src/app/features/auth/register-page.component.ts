import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { switchMap, tap } from 'rxjs';
import { AccountsApiService } from '../../core/api/accounts-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { AuthApiService } from '../../core/api/auth-api.service';
import { HOME, SIGN_IN_PATH } from '../../core/auth/access';
import { activeLanguage } from '../../core/state/language.store';
import { SessionStore } from '../../core/state/session.store';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { focusWhenRendered } from '../../shared/ui/focus';
import { PASSWORDS_DIFFER } from '../../shared/ui/passwords';
import { RevealButtonComponent, SecretInputDirective } from '../../shared/ui/reveal.component';
import { AuthFrameComponent } from './auth-frame.component';

type Field = 'name' | 'email' | 'password' | 'confirm' | 'code';
/** The page's two steps (R24, D53): the details, then the code emailed to the address. */
export type RegisterStep = 'details' | 'code';

/** The fields each step shows: an error for a field the step does not show goes to the banner. */
const FIELDS_OF: Record<RegisterStep, readonly Field[]> = { details: ['name', 'email', 'password', 'confirm'], code: ['code'] };

/**
 * The field an account error belongs to (`Account.Email*` to the email, `Account.Code*` to the code, and so on). Asking
 * for a new code too soon says nothing about the code typed, so it is a banner (EV2's shots showed it under *Code*).
 */
function fieldOf(code: string): Field | null {
  if (code === 'Account.CodeResendTooSoon') return null;
  if (code.startsWith('Account.Email')) return 'email';
  if (code.startsWith('Account.Name')) return 'name';
  if (code.startsWith('Account.Password')) return 'password';
  if (code.startsWith('Account.Code')) return 'code';
  return null;
}

/**
 * A student creates their own account (R15; only students register, D42) with a university email they prove is theirs
 * (R23, R24, D53): the details first, which ask the API to email a 6-digit code (`POST /accounts/register/code`), then
 * the code (`POST /accounts/register/verify`), which creates the account. Verifying does not sign in on the API, so the
 * page signs in with the same email and password right after and opens the menu. Which emails are accepted, how long a
 * code lasts and when a new one may be sent are the API's: the page shows its answers. *Confirm password* is the form's:
 * a mismatch shows under it on submit and nothing is sent.
 */
@Component({
  selector: 'cc-register-page',
  imports: [FormsModule, RouterLink, AuthFrameComponent, ButtonComponent, FieldComponent, InputDirective, RevealButtonComponent, SecretInputDirective],
  template: `
    <cc-auth-frame>
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl">@if (step() === 'details') {<ng-container i18n="@@register.heading">Create an account</ng-container>} @else {<ng-container i18n="@@register.checkEmail">Check your email</ng-container>}</h1>
      @if (step() === 'details') {
        <p class="mt-2 text-base text-fg-muted" i18n="@@register.lede">For students, with a university email. Canteen staff get their account from the administrator.</p>
      } @else {
        <p class="mt-2 text-base text-fg-muted" data-sent-to i18n="@@register.sentTo">We sent a 6-digit code to <strong class="block break-all font-semibold text-fg">{{ sentTo() }}</strong> Enter it to create your account.</p>
        <p class="mt-1 text-sm text-fg-muted" data-spam-hint i18n="@@register.spamHint">Not there? Look in your spam or junk folder.</p>
      }

      @if (step() === 'details') {
        <form (ngSubmit)="sendCode()" novalidate class="mt-8 grid gap-5 rounded-lg border border-rim bg-surface p-4 md:p-6">
          @if (error()) {
            <div role="alert" class="rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold leading-6 text-danger">{{ error() }}</div>
          }
          <cc-field label="Name" i18n-label="@@field.name" [error]="fieldError().name ?? ''">
            <input ccInput name="name" autocomplete="name" [(ngModel)]="name">
          </cc-field>
          <cc-field label="Email" i18n-label="@@field.email" hint="Your university email. We send a code to it." i18n-hint="@@register.emailHint" [error]="fieldError().email ?? ''">
            <input ccInput type="email" name="email" autocomplete="email" spellcheck="false" [(ngModel)]="email">
          </cc-field>
          <cc-field label="Password" i18n-label="@@field.password" hint="8 characters or more. A short phrase is easy to remember." i18n-hint="@@register.passwordHint" [error]="fieldError().password ?? ''">
            <input ccInput ccSecret #secret="ccSecret" type="password" name="password" autocomplete="new-password" [ngModel]="password()" (ngModelChange)="password.set($event); clearMismatch()">
            <button ccReveal [secret]="secret"></button>
          </cc-field>
          <cc-field label="Confirm password" i18n-label="@@field.confirmPassword" [error]="fieldError().confirm ?? ''">
            <input ccInput ccSecret #confirmSecret="ccSecret" type="password" name="confirm" autocomplete="new-password" [ngModel]="confirm()" (ngModelChange)="confirm.set($event); clearMismatch()">
            <button ccReveal [secret]="confirmSecret"></button>
          </cc-field>
          <button ccButton size="lg" type="submit" [disabled]="busy() || !complete()">@if (busy()) {<ng-container i18n="@@register.sending">Sending the code</ng-container>} @else {<ng-container i18n="@@register.sendCode">Send code</ng-container>}</button>
        </form>
      } @else {
        <form (ngSubmit)="verify()" novalidate class="mt-8 grid gap-5 rounded-lg border border-rim bg-surface p-4 md:p-6">
          @if (error()) {
            <div role="alert" class="rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold leading-6 text-danger">{{ error() }}</div>
          } @else if (notice()) {
            <div role="status" class="rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold leading-6 text-ok">{{ notice() }}</div>
          }
          <cc-field label="Code" i18n-label="@@field.code" hint="6 digits, from the email. Look in spam if it is not there." i18n-hint="@@register.codeHint" [error]="fieldError().code ?? ''">
            <input ccInput name="code" class="font-display text-lg tracking-widest" inputmode="numeric" autocomplete="one-time-code" maxlength="6" spellcheck="false" [ngModel]="code()" (ngModelChange)="code.set($event)">
          </cc-field>
          <button ccButton size="lg" type="submit" [disabled]="busy() || code().trim() === ''">@if (busy()) {<ng-container i18n="@@register.creating">Creating your account</ng-container>} @else {<ng-container i18n="@@register.create">Create account</ng-container>}</button>
          <div class="flex flex-wrap gap-3">
            <button ccButton variant="secondary" type="button" (click)="resend()" [disabled]="busy()" i18n="@@register.resend">Send a new code</button>
            <button ccButton variant="quiet" type="button" (click)="changeDetails()" [disabled]="busy()" i18n="@@register.changeDetails">Change details</button>
          </div>
        </form>
      }

      <p class="mt-6 text-sm text-fg-muted" i18n="@@register.haveAccount">Already have an account? <a [routerLink]="signInPath" class="font-semibold text-fg underline underline-offset-2">Sign in</a></p>
    </cc-auth-frame>
  `
})
export class RegisterPageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly accounts = inject(AccountsApiService);
  private readonly auth = inject(AuthApiService);
  private readonly session = inject(SessionStore);
  private readonly router = inject(Router);
  readonly signInPath = SIGN_IN_PATH.student;
  private readonly focus = focusWhenRendered();

  readonly step = signal<RegisterStep>('details');
  readonly name = signal('');
  readonly email = signal('');
  readonly password = signal('');
  readonly confirm = signal('');
  readonly code = signal('');
  /** The address the code went to, as the API wrote it back. */
  readonly sentTo = signal('');
  readonly busy = signal(false);
  readonly error = signal('');
  readonly notice = signal('');
  readonly fieldError = signal<Partial<Record<Field, string>>>({});
  readonly complete = computed(() => this.name().trim() !== '' && this.email().trim() !== '' && this.password() !== '');

  /** Step 1: checks the form's own field, then asks the API to email a code. */
  sendCode(): void {
    if (this.busy() || !this.complete()) return;
    this.error.set('');
    if (this.confirm() !== this.password()) {
      this.fieldError.set({ confirm: PASSWORDS_DIFFER });
      return;
    }
    this.send('');
  }

  /** Step 2: a new code to the same address, with the same details; the API says when one may be sent. */
  resend(): void {
    if (this.busy()) return;
    this.send($localize`:@@register.resent:A new code is on its way. Only the newest code works.`);
  }

  /**
   * Step 2: the code creates the account, then the page signs in with the kept password. When the account was created
   * but the sign-in fails, the account exists: the student signs in on the sign-in page, which says so.
   */
  verify(): void {
    if (this.busy() || this.code().trim() === '') return;
    this.start();
    const email = this.sentTo();
    const password = this.password();
    let isCreated = false;
    this.accounts.verifyRegistration({ email, code: this.code().trim() }).pipe(
      tap(() => { isCreated = true; }),
      switchMap(() => this.auth.signIn({ email, password })),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe({
      next: account => {
        this.session.signedIn(account);
        void this.router.navigateByUrl(HOME[account.role]);
      },
      error: (error: unknown) => {
        if (isCreated) {
          void this.router.navigate([this.signInPath], { queryParams: { reason: 'created' } });
          return;
        }
        // A sign-up the API no longer holds (verified elsewhere, or replaced) starts again from the details.
        if (problemCode(error) === 'Account.RegistrationNotFound') this.show('details');
        this.fail(error, $localize`:@@register.createFailed:Your account could not be created. Try again.`);
      }
    });
  }

  /** Back to the details, as typed; sending them again sends a new code. */
  changeDetails(): void {
    this.show('details');
    this.code.set('');
    this.notice.set('');
    this.error.set('');
    this.fieldError.set({});
  }

  /** A change to either password takes the mismatch away until the next submit. */
  clearMismatch(): void {
    if (this.fieldError().confirm) this.fieldError.update(errors => ({ ...errors, confirm: undefined }));
  }

  private send(notice: string): void {
    this.start();
    this.accounts.sendRegistrationCode({ email: this.email().trim(), name: this.name().trim(), password: this.password(), language: activeLanguage() }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: sent => {
        this.busy.set(false);
        this.sentTo.set(sent.email);
        this.code.set('');
        this.notice.set(notice);
        this.show('code');
      },
      error: (error: unknown) => this.fail(error, $localize`:@@register.sendFailed:The code could not be sent. Try again.`)
    });
  }

  /**
   * Shows a step. The other step's form is replaced, the pressed button with it, so the focus goes to the heading,
   * which now says the new step: a screen reader hears it and a keyboard continues from the form's start. Sending a
   * new code stays on the step and moves nothing.
   */
  private show(step: RegisterStep): void {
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
    const message = problemMessage(error, fallback);
    const field = fieldOf(problemCode(error));
    if (field && FIELDS_OF[this.step()].includes(field)) this.fieldError.set({ [field]: message });
    else this.error.set(message);
  }
}
