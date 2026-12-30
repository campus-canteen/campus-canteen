import { Component, DestroyRef, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { problemMessage } from '../../core/api/api-error';
import { SIGN_IN_PAGE_OF, SIGN_IN_PATH } from '../../core/auth/access';
import { SessionStore } from '../../core/state/session.store';
import { ButtonComponent } from '../../shared/ui/button.component';
import { ChangePasswordButtonComponent } from './change-password-button.component';

/**
 * Sign out, which returns to that account's sign-in page. In the staff rail (`rail`) also who is signed in (name and
 * email, as the API said) and *Change password*; the student's Me shows only the button, beside its title: its Account
 * section holds the name and the email.
 */
@Component({
  selector: 'cc-account-card',
  imports: [ButtonComponent, ChangePasswordButtonComponent],
  template: `
    @if (session.account(); as account) {
      @if (rail()) {
        <p class="text-sm font-semibold text-fg">{{ account.name }}</p>
        <p class="break-all text-sm text-fg-muted">{{ account.email }}</p>
      }
      @if (error()) { <p role="alert" class="mt-2 text-sm font-semibold text-danger">{{ error() }}</p> }
      <div class="flex flex-wrap" [class]="rail() ? '-mx-2.5 mt-1' : ''">
        <button ccButton [size]="rail() ? 'sm' : 'md'" [variant]="rail() ? 'quiet' : 'secondary'" type="button" (click)="signOut()" [disabled]="busy()" i18n="@@account.signOut">Sign out</button>
        @if (rail()) { <cc-change-password-button size="sm" variant="quiet" /> }
      </div>
    }
  `,
  host: { class: 'block' }
})
export class AccountCardComponent {
  private readonly destroyRef = inject(DestroyRef);
  readonly session = inject(SessionStore);
  private readonly router = inject(Router);
  /** At the foot of the staff rail: who is signed in and *Change password* too. */
  readonly rail = input(false);
  readonly busy = signal(false);
  readonly error = signal('');

  signOut(): void {
    const account = this.session.account();
    if (!account || this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    this.session.signOut().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => void this.router.navigateByUrl(SIGN_IN_PATH[SIGN_IN_PAGE_OF[account.role]]),
      error: (error: unknown) => {
        this.busy.set(false);
        this.error.set(problemMessage(error, $localize`:@@account.signOutFailed:Signing out did not work. Try again.`));
      }
    });
  }
}
