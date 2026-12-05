import { Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { problemMessage } from '../../core/api/api-error';
import { SIGN_IN_PAGE_OF, SIGN_IN_PATH } from '../../core/auth/access';
import { SessionStore } from '../../core/state/session.store';
import { ButtonComponent } from '../../shared/ui/button.component';

/** Who is signed in (name and email, as the API said) and Sign out, which returns to that account's sign-in page. */
@Component({
  selector: 'cc-account-card',
  imports: [ButtonComponent],
  template: `
    @if (session.account(); as account) {
      <p class="font-semibold text-fg">{{ account.name }}</p>
      <p class="break-all text-sm text-fg-muted">{{ account.email }}</p>
      @if (error()) { <p role="alert" class="mt-2 text-sm font-semibold text-danger">{{ error() }}</p> }
      <button ccButton variant="secondary" type="button" class="mt-3" (click)="signOut()" [disabled]="busy()" i18n="@@account.signOut">Sign out</button>
    }
  `,
  host: { class: 'block' }
})
export class AccountCardComponent {
  readonly session = inject(SessionStore);
  private readonly router = inject(Router);
  readonly busy = signal(false);
  readonly error = signal('');

  signOut(): void {
    const account = this.session.account();
    if (!account || this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    this.session.signOut().subscribe({
      next: () => void this.router.navigateByUrl(SIGN_IN_PATH[SIGN_IN_PAGE_OF[account.role]]),
      error: (error: unknown) => {
        this.busy.set(false);
        this.error.set(problemMessage(error, $localize`:@@account.signOutFailed:Signing out did not work. Try again.`));
      }
    });
  }
}
