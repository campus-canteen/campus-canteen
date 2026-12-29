import { Component, DestroyRef, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { problemMessage } from '../../core/api/api-error';
import { SIGN_IN_PAGE_OF, SIGN_IN_PATH } from '../../core/auth/access';
import { SessionStore } from '../../core/state/session.store';
import { ButtonComponent } from '../../shared/ui/button.component';
import { DialogComponent } from '../../shared/ui/dialog.component';
import { ChangePasswordComponent } from './change-password.component';

/**
 * Who is signed in (name and email, as the API said) and Sign out, which returns to that account's sign-in page. In the
 * staff rail (`changePassword`) it also opens *Change password* in a dialog (R26, PW3); the student's Me has a section.
 */
@Component({
  selector: 'cc-account-card',
  imports: [ButtonComponent, DialogComponent, ChangePasswordComponent],
  template: `
    @if (session.account(); as account) {
      <p class="text-sm font-semibold text-fg">{{ account.name }}</p>
      <p class="break-all text-sm text-fg-muted">{{ account.email }}</p>
      @if (error()) { <p role="alert" class="mt-2 text-sm font-semibold text-danger">{{ error() }}</p> }
      <div class="flex flex-wrap" [class]="changePassword() ? '-mx-2.5 mt-1' : 'mt-3'">
        <button ccButton [size]="changePassword() ? 'sm' : 'md'" [variant]="changePassword() ? 'quiet' : 'secondary'" type="button" (click)="signOut()" [disabled]="busy()" i18n="@@account.signOut">Sign out</button>
        @if (changePassword()) {
          <button ccButton size="sm" variant="quiet" type="button" class="whitespace-nowrap" (click)="dialogOpen.set(true)" aria-haspopup="dialog" data-open-change-password i18n="@@password.change">Change password</button>
        }
      </div>
      @if (changePassword()) {
        <cc-dialog heading="Change password" i18n-heading="@@password.change" [open]="dialogOpen()" (closed)="dialogOpen.set(false)">
          <cc-change-password class="mt-4" />
        </cc-dialog>
      }
    }
  `,
  host: { class: 'block' }
})
export class AccountCardComponent {
  private readonly destroyRef = inject(DestroyRef);
  readonly session = inject(SessionStore);
  private readonly router = inject(Router);
  /** The staff rail's card offers *Change password* in a dialog. */
  readonly changePassword = input(false);
  readonly dialogOpen = signal(false);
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
