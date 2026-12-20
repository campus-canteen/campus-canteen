import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AccountsApiService } from '../../core/api/accounts-api.service';
import { problemMessage } from '../../core/api/api-error';
import { Profile } from '../../core/models/api.models';
import { LanguageSwitchComponent } from '../../shared/ui/language-switch.component';
import { ChangePasswordComponent } from '../shell/change-password.component';
import { SessionsComponent } from './sessions.component';
import { ProfileNameComponent } from './profile-name.component';

/**
 * The staff profile (D68), one page in each staff area's rail (`/manage/profile`, `/counter/profile`, `/admin/profile`):
 * the name (R36), the language saved to the account and the password (R26). Staff hide no allergens, have no data to
 * download and are never deleted, only deactivated by the administrator (D42).
 */
@Component({
  selector: 'cc-staff-profile-page',
  imports: [ProfileNameComponent, LanguageSwitchComponent, ChangePasswordComponent, SessionsComponent],
  template: `
    <main class="mx-auto max-w-2xl px-4 py-6 md:px-8 md:py-10">
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl" i18n="@@profile.title">Profile</h1>
      <section class="mt-8 rounded-lg border border-rim bg-surface p-4" aria-labelledby="profile-name-title">
        <h2 id="profile-name-title" class="font-display text-xl font-bold text-fg" i18n="@@me.account">Account</h2>
        @if (profile(); as current) {
          <cc-profile-name class="mt-3" [profile]="current" (saved)="profile.set($event)" />
        } @else if (loadError()) {
          <p role="alert" class="mt-3 text-sm font-semibold text-danger">{{ loadError() }}</p>
        } @else {
          <p class="mt-3 text-sm text-fg-muted" i18n="@@profile.loading">Loading your profile.</p>
        }
      </section>
      <section class="mt-8 rounded-lg border border-rim bg-surface p-4" aria-labelledby="profile-language-title">
        <h2 id="profile-language-title" class="font-display text-xl font-bold text-fg" i18n="@@language.title">Language</h2>
        <p class="mb-3 mt-1 text-sm text-fg-muted" i18n="@@profile.languageHint">Saved to your account. Changing it reloads the page.</p>
        <cc-language-switch (saved)="profile.set($event)" />
      </section>
      <section class="mt-8 rounded-lg border border-rim bg-surface p-4" aria-labelledby="profile-password-title">
        <h2 id="profile-password-title" class="font-display text-xl font-bold text-fg" i18n="@@password.change">Change password</h2>
        <p class="mb-4 mt-1 text-sm text-fg-muted" i18n="@@me.passwordHint">Your other devices are signed out when it changes.</p>
        <cc-change-password />
      </section>
      <section class="mt-8 rounded-lg border border-rim bg-surface p-4" aria-labelledby="profile-sessions-title" data-sessions-section>
        <h2 id="profile-sessions-title" class="font-display text-xl font-bold text-fg" i18n="@@sessions.title">Where you are signed in</h2>
        <p class="mb-4 mt-1 text-sm text-fg-muted" i18n="@@sessions.hint">Sign out a device you no longer use, or every device at once.</p>
        <cc-sessions />
      </section>
    </main>
  `
})
export class StaffProfilePageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly accounts = inject(AccountsApiService);
  readonly profile = signal<Profile | null>(null);
  readonly loadError = signal('');

  constructor() {
    this.accounts.getProfile().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: profile => this.profile.set(profile),
      error: (error: unknown) => this.loadError.set(problemMessage(error, $localize`:@@profile.loadFailed:Your profile could not be loaded. Try again.`))
    });
  }
}
