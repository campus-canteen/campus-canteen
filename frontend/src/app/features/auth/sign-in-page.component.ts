import { Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { map, of, switchMap } from 'rxjs';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { AuthApiService } from '../../core/api/auth-api.service';
import { SIGN_IN_PAGE_OF, SIGN_IN_PATH, SignInPage, landingFor } from '../../core/auth/access';
import { SessionStore } from '../../core/state/session.store';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { RevealButtonComponent, SecretInputDirective } from '../../shared/ui/reveal.component';
import { AuthFrameComponent } from './auth-frame.component';

/** What each of the three sign-in pages says (ADR-042 *Sign-in pages*). */
export const SIGN_IN_PAGES: Readonly<Record<SignInPage, { heading: string; lede: string; link: string; wrongPage: string }>> = {
  student: {
    heading: $localize`:@@signIn.student.heading:Sign in`,
    lede: $localize`:@@signIn.student.lede:Order lunch before the cutoff and pick it up in your window.`,
    link: $localize`:@@signIn.student.link:Student sign-in`,
    wrongPage: $localize`:@@signIn.student.wrongPage:This page is for students. Your account signs in on its own page.`
  },
  staff: {
    heading: $localize`:@@signIn.staff.heading:Staff sign-in`,
    lede: $localize`:@@signIn.staff.lede:For the canteen manager and counter staff.`,
    link: $localize`:@@signIn.staff.link:Staff sign-in`,
    wrongPage: $localize`:@@signIn.staff.wrongPage:This page is for the canteen manager and counter staff. Your account signs in on its own page.`
  },
  admin: {
    heading: $localize`:@@signIn.admin.heading:Administrator sign-in`,
    lede: $localize`:@@signIn.admin.lede:For managing the staff accounts.`,
    link: $localize`:@@signIn.admin.link:Administrator sign-in`,
    wrongPage: $localize`:@@signIn.admin.wrongPage:This page is for the administrator. Your account signs in on its own page.`
  }
};

/**
 * One sign-in page per kind of account (the page comes from the route's data): students, the manager and counter staff,
 * the administrator. All call the same API route; an account signed in on another kind's page is signed out again and
 * pointed to its own page. After signing in, the page asked for (`next`) when it is in the account's area, else its home.
 * The administrator's page also asks for the code of an authenticator app (R17); an administrator on another page gets
 * `Account.CodeRequired` from the API and is pointed to its own page. Too many wrong sign-ins lock an email for a while
 * (R30, `Account.TooManySignIns`): the message says how long, and the student's page also links to a new password,
 * which lifts the lock at once.
 */
@Component({
  selector: 'cc-sign-in-page',
  imports: [FormsModule, RouterLink, AuthFrameComponent, ButtonComponent, FieldComponent, InputDirective, RevealButtonComponent, SecretInputDirective],
  template: `
    <cc-auth-frame>
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl">{{ copy().heading }}</h1>
      <p class="mt-2 text-base text-fg-muted">{{ copy().lede }}</p>

      <form (ngSubmit)="submit()" novalidate class="mt-8 grid gap-5 rounded-lg border border-rim bg-surface p-4 md:p-6">
        @if (error()) {
          <div role="alert" class="rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold leading-6 text-danger">
            {{ error() }}
            @if (otherPage(); as other) {
              <a [routerLink]="paths[other]" class="ml-1 text-danger underline underline-offset-2" i18n="@@signIn.goTo">Go to {{ pages[other].link }}</a>
            }
            @if (locked() && page() === 'student') {
              <!-- On a line of its own at a tap's height: a sentence long enough to wrap in French. -->
              <a routerLink="/forgot-password" class="flex min-h-tap w-fit items-center text-danger underline underline-offset-2" i18n="@@signIn.lockedReset">Set a new password to sign in now</a>
            }
          </div>
        } @else if (reason() === 'ended') {
          <p role="status" class="rounded border border-closed/40 bg-closed-soft p-4 text-sm font-semibold text-closed" i18n="@@signIn.ended">Your sign-in has ended. Sign in again to continue.</p>
        } @else if (reason() === 'created') {
          <p role="status" class="rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok" i18n="@@signIn.created">Your account was created. Sign in with your email and password.</p>
        } @else if (reason() === 'reset') {
          <p role="status" class="rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok" i18n="@@signIn.reset">Your password is changed. Sign in with the new one.</p>
        } @else if (reason() === 'everywhere') {
          <p role="status" class="rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok" i18n="@@signIn.everywhere">You are signed out on every device. Sign in again to continue here.</p>
        } @else if (reason() === 'deleted') {
          <p role="status" class="rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok" i18n="@@signIn.deleted">Your account is deleted. Your orders stay in the canteen’s records without your name.</p>
        }
        <cc-field label="Email" i18n-label="@@field.email">
          <input ccInput type="email" name="email" autocomplete="username" spellcheck="false" [(ngModel)]="email">
        </cc-field>
        <cc-field label="Password" i18n-label="@@field.password">
          <input ccInput ccSecret #secret="ccSecret" type="password" name="password" autocomplete="current-password" [(ngModel)]="password">
          <button ccReveal [secret]="secret"></button>
        </cc-field>
        @if (page() === 'student') {
          <a routerLink="/forgot-password" class="-mt-2 inline-flex min-h-tap items-center justify-self-start text-sm font-semibold text-fg underline underline-offset-2" i18n="@@signIn.forgot">Forgot your password?</a>
        }
        @if (page() === 'admin') {
          <cc-field label="Authenticator code" i18n-label="@@field.authenticatorCode" hint="The 6 digits your authenticator app shows now." i18n-hint="@@signIn.codeHint">
            <!-- A number, so the display face with tabular figures (rule 13), spaced for reading six digits off a phone;
                 hidden like the password until its button shows it. -->
            <input ccInput ccSecret #codeSecret="ccSecret" class="font-display text-lg tracking-[0.2em]" type="password" name="code" inputmode="numeric" autocomplete="one-time-code" maxlength="7" spellcheck="false" [(ngModel)]="code">
            <button ccReveal [secret]="codeSecret" noun="code"></button>
          </cc-field>
        }
        <button ccButton size="lg" type="submit" [disabled]="busy() || !complete()">@if (busy()) {<ng-container i18n="@@signIn.busy">Signing in</ng-container>} @else {<ng-container i18n="@@signIn.submit">Sign in</ng-container>}</button>
      </form>

      <nav aria-label="Other sign-in pages" i18n-aria-label="@@signIn.otherPages" class="mt-6 grid gap-2 text-sm text-fg-muted">
        @if (page() === 'student') {
          <p i18n="@@signIn.newHere">New here? <a routerLink="/register" class="font-semibold text-fg underline underline-offset-2">Create an account</a></p>
          <p i18n="@@signIn.canteenStaff">Canteen staff: <a [routerLink]="paths.staff" class="font-semibold text-fg underline underline-offset-2">{{ pages.staff.link }}</a></p>
        } @else {
          <p i18n="@@signIn.aStudent">A student? <a [routerLink]="paths.student" class="font-semibold text-fg underline underline-offset-2">{{ pages.student.link }}</a></p>
          @if (page() === 'staff') {
            <p i18n="@@signIn.theAdministrator">The administrator: <a [routerLink]="paths.admin" class="font-semibold text-fg underline underline-offset-2">{{ pages.admin.link }}</a></p>
          } @else {
            <p i18n="@@signIn.canteenStaff">Canteen staff: <a [routerLink]="paths.staff" class="font-semibold text-fg underline underline-offset-2">{{ pages.staff.link }}</a></p>
          }
        }
      </nav>
    </cc-auth-frame>
  `
})
export class SignInPageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly auth = inject(AuthApiService);
  private readonly session = inject(SessionStore);
  private readonly router = inject(Router);
  readonly pages = SIGN_IN_PAGES;
  readonly paths = SIGN_IN_PATH;

  /** From the route's data. */
  readonly page = input<SignInPage>('student');
  /**
   * From the query: the page to return to; `ended` when the sign-in ran out, `created` when the register page made the
   * account but could not sign in with it, `reset` after the forgot password page set a new one (R25).
   */
  readonly next = input<string | undefined>();
  readonly reason = input<string | undefined>();

  readonly copy = computed(() => SIGN_IN_PAGES[this.page()]);
  readonly email = signal('');
  readonly password = signal('');
  /** The administrator's authenticator code (R17); only the administrator's page asks for it. */
  readonly code = signal('');
  readonly busy = signal(false);
  readonly error = signal('');
  /** The page the account belongs to, when it signed in on another kind's page. */
  readonly otherPage = signal<SignInPage | null>(null);
  /** The last answer was R30's lock (D62). */
  readonly locked = signal(false);
  readonly complete = computed(() =>
    this.email().trim() !== '' && this.password() !== '' && (this.page() !== 'admin' || this.code().trim() !== ''));

  submit(): void {
    if (this.busy() || !this.complete()) return;
    this.busy.set(true);
    this.notify('');
    const code = this.page() === 'admin' ? { code: this.code().trim() } : {};
    this.auth.signIn({ email: this.email().trim(), password: this.password(), ...code }).pipe(
      // The cookie is already set: an account of another kind is signed out before it is pointed to its own page.
      switchMap(account => SIGN_IN_PAGE_OF[account.role] === this.page() ? of(account) : this.auth.signOut().pipe(map(() => account))),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe({
      next: account => {
        const own = SIGN_IN_PAGE_OF[account.role];
        if (own !== this.page()) {
          this.busy.set(false);
          this.password.set('');
          this.notify(this.copy().wrongPage, own);
          return;
        }
        this.session.signedIn(account);
        void this.router.navigateByUrl(landingFor(account.role, this.next() ?? ''));
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.password.set('');
        this.code.set('');
        // An administrator on another page: its password was right, but only its own page asks for the code.
        if (problemCode(error) === 'Account.CodeRequired' && this.page() !== 'admin') {
          this.notify(this.copy().wrongPage, 'admin');
          return;
        }
        this.notify(problemMessage(error, $localize`:@@signIn.failed:Signing in did not work. Try again.`));
        this.locked.set(problemCode(error) === 'Account.TooManySignIns');
      }
    });
  }

  private notify(error: string, otherPage: SignInPage | null = null): void {
    this.error.set(error);
    this.locked.set(false);
    this.otherPage.set(otherPage);
  }
}
