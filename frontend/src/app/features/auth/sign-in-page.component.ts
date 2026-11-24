import { Component, computed, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { map, of, switchMap } from 'rxjs';
import { problemMessage } from '../../core/api/api-error';
import { AuthApiService } from '../../core/api/auth-api.service';
import { SIGN_IN_PAGE_OF, SIGN_IN_PATH, SignInPage, landingFor } from '../../core/auth/access';
import { SessionStore } from '../../core/state/session.store';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { AuthFrameComponent } from './auth-frame.component';

/** What each of the three sign-in pages says (ADR-042 *Sign-in pages*). */
export const SIGN_IN_PAGES: Readonly<Record<SignInPage, { heading: string; lede: string; link: string; who: string }>> = {
  student: { heading: 'Sign in', lede: 'Order lunch before the cutoff and pick it up in your window.', link: 'Student sign-in', who: 'students' },
  staff: { heading: 'Staff sign-in', lede: 'For the canteen manager and counter staff.', link: 'Staff sign-in', who: 'the canteen manager and counter staff' },
  admin: { heading: 'Administrator sign-in', lede: 'For managing the staff accounts.', link: 'Administrator sign-in', who: 'the administrator' }
};

/**
 * One sign-in page per kind of account (the page comes from the route's data): students, the manager and counter staff,
 * the administrator. All call the same API route; an account signed in on another kind's page is signed out again and
 * pointed to its own page. After signing in, the page asked for (`next`) when it is in the account's area, else its home.
 */
@Component({
  selector: 'cc-sign-in-page',
  imports: [FormsModule, RouterLink, AuthFrameComponent, ButtonComponent, FieldComponent, InputDirective],
  template: `
    <cc-auth-frame>
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl">{{ copy().heading }}</h1>
      <p class="mt-2 text-base text-fg-muted">{{ copy().lede }}</p>

      <form (ngSubmit)="submit()" novalidate class="mt-8 grid gap-5 rounded-lg border border-rim bg-surface p-4 md:p-6">
        @if (error()) {
          <div role="alert" class="rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold leading-6 text-danger">
            {{ error() }}
            @if (otherPage(); as other) {
              <a [routerLink]="paths[other]" class="ml-1 text-danger underline underline-offset-2">Go to {{ pages[other].link }}</a>
            }
          </div>
        } @else if (reason() === 'ended') {
          <p role="status" class="rounded border border-closed/40 bg-closed-soft p-4 text-sm font-semibold text-closed">Your sign-in has ended. Sign in again to continue.</p>
        }
        <cc-field label="Email">
          <input ccInput type="email" name="email" autocomplete="username" spellcheck="false" [(ngModel)]="email">
        </cc-field>
        <cc-field label="Password">
          <input ccInput type="password" name="password" autocomplete="current-password" [(ngModel)]="password">
        </cc-field>
        <button ccButton size="lg" type="submit" [disabled]="busy() || !complete()">{{ busy() ? 'Signing in' : 'Sign in' }}</button>
      </form>

      <nav aria-label="Other sign-in pages" class="mt-6 grid gap-2 text-sm text-fg-muted">
        @if (page() === 'student') {
          <p>New here? <a routerLink="/register" class="font-semibold text-fg underline underline-offset-2">Create an account</a></p>
          <p>Canteen staff: <a [routerLink]="paths.staff" class="font-semibold text-fg underline underline-offset-2">{{ pages.staff.link }}</a></p>
        } @else {
          <p>A student? <a [routerLink]="paths.student" class="font-semibold text-fg underline underline-offset-2">{{ pages.student.link }}</a></p>
          @if (page() === 'staff') {
            <p>The administrator: <a [routerLink]="paths.admin" class="font-semibold text-fg underline underline-offset-2">{{ pages.admin.link }}</a></p>
          } @else {
            <p>Canteen staff: <a [routerLink]="paths.staff" class="font-semibold text-fg underline underline-offset-2">{{ pages.staff.link }}</a></p>
          }
        }
      </nav>
    </cc-auth-frame>
  `
})
export class SignInPageComponent {
  private readonly auth = inject(AuthApiService);
  private readonly session = inject(SessionStore);
  private readonly router = inject(Router);
  readonly pages = SIGN_IN_PAGES;
  readonly paths = SIGN_IN_PATH;

  /** From the route's data. */
  readonly page = input<SignInPage>('student');
  /** From the query: the page to return to, and `ended` when the sign-in ran out. */
  readonly next = input<string | undefined>();
  readonly reason = input<string | undefined>();

  readonly copy = computed(() => SIGN_IN_PAGES[this.page()]);
  readonly email = signal('');
  readonly password = signal('');
  readonly busy = signal(false);
  readonly error = signal('');
  /** The page the account belongs to, when it signed in on another kind's page. */
  readonly otherPage = signal<SignInPage | null>(null);
  readonly complete = computed(() => this.email().trim() !== '' && this.password() !== '');

  submit(): void {
    if (this.busy() || !this.complete()) return;
    this.busy.set(true);
    this.notify('');
    this.auth.signIn({ email: this.email().trim(), password: this.password() }).pipe(
      // The cookie is already set: an account of another kind is signed out before it is pointed to its own page.
      switchMap(account => SIGN_IN_PAGE_OF[account.role] === this.page() ? of(account) : this.auth.signOut().pipe(map(() => account)))
    ).subscribe({
      next: account => {
        const own = SIGN_IN_PAGE_OF[account.role];
        if (own !== this.page()) {
          this.busy.set(false);
          this.password.set('');
          this.notify(`This page is for ${this.copy().who}. Your account signs in on its own page.`, own);
          return;
        }
        this.session.signedIn(account);
        void this.router.navigateByUrl(landingFor(account.role, this.next() ?? ''));
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.password.set('');
        this.notify(problemMessage(error, 'Signing in did not work. Try again.'));
      }
    });
  }

  private notify(error: string, otherPage: SignInPage | null = null): void {
    this.error.set(error);
    this.otherPage.set(otherPage);
  }
}
