import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { switchMap } from 'rxjs';
import { AccountsApiService } from '../../core/api/accounts-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { AuthApiService } from '../../core/api/auth-api.service';
import { HOME, SIGN_IN_PATH } from '../../core/auth/access';
import { SessionStore } from '../../core/state/session.store';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { AuthFrameComponent } from './auth-frame.component';

type Field = 'name' | 'email' | 'password';

/** The field an account error belongs to (`Account.Email*` to the email, and so on); anything else is a banner. */
function fieldOf(code: string): Field | null {
  if (code.startsWith('Account.Email')) return 'email';
  if (code.startsWith('Account.Name')) return 'name';
  if (code.startsWith('Account.Password')) return 'password';
  return null;
}

/**
 * A student creates their own account (R15; only students register, D42). Registering does not sign in on the API, so
 * the page signs in with the same email and password right after and opens the menu.
 */
@Component({
  selector: 'cc-register-page',
  imports: [FormsModule, RouterLink, AuthFrameComponent, ButtonComponent, FieldComponent, InputDirective],
  template: `
    <cc-auth-frame>
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl">Create an account</h1>
      <p class="mt-2 text-base text-fg-muted">For students. Canteen staff get their account from the administrator.</p>

      <form (ngSubmit)="submit()" novalidate class="mt-8 grid gap-5 rounded-lg border border-rim bg-surface p-4 md:p-6">
        @if (error()) {
          <div role="alert" class="rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold leading-6 text-danger">{{ error() }}</div>
        }
        <cc-field label="Name" [error]="fieldError().name ?? ''">
          <input ccInput name="name" autocomplete="name" [(ngModel)]="name">
        </cc-field>
        <cc-field label="Email" [error]="fieldError().email ?? ''">
          <input ccInput type="email" name="email" autocomplete="email" spellcheck="false" [(ngModel)]="email">
        </cc-field>
        <cc-field label="Password" hint="8 characters or more. A short phrase is easy to remember." [error]="fieldError().password ?? ''">
          <input ccInput type="password" name="password" autocomplete="new-password" [(ngModel)]="password">
        </cc-field>
        <button ccButton size="lg" type="submit" [disabled]="busy() || !complete()">{{ busy() ? 'Creating your account' : 'Create account' }}</button>
      </form>

      <p class="mt-6 text-sm text-fg-muted">Already have an account? <a [routerLink]="signInPath" class="font-semibold text-fg underline underline-offset-2">Sign in</a></p>
    </cc-auth-frame>
  `
})
export class RegisterPageComponent {
  private readonly accounts = inject(AccountsApiService);
  private readonly auth = inject(AuthApiService);
  private readonly session = inject(SessionStore);
  private readonly router = inject(Router);
  readonly signInPath = SIGN_IN_PATH.student;

  readonly name = signal('');
  readonly email = signal('');
  readonly password = signal('');
  readonly busy = signal(false);
  readonly error = signal('');
  readonly fieldError = signal<Partial<Record<Field, string>>>({});
  readonly complete = computed(() => this.name().trim() !== '' && this.email().trim() !== '' && this.password() !== '');

  submit(): void {
    if (this.busy() || !this.complete()) return;
    this.busy.set(true);
    this.error.set('');
    this.fieldError.set({});
    const email = this.email().trim();
    const password = this.password();
    this.accounts.register({ email, name: this.name().trim(), password }).pipe(
      switchMap(() => this.auth.signIn({ email, password }))
    ).subscribe({
      next: account => {
        this.session.signedIn(account);
        void this.router.navigateByUrl(HOME[account.role]);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        const message = problemMessage(error, 'Your account could not be created. Try again.');
        const field = fieldOf(problemCode(error));
        if (field) this.fieldError.set({ [field]: message });
        else this.error.set(message);
      }
    });
  }
}
