import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AccountsApiService } from '../../core/api/accounts-api.service';
import { problemMessage } from '../../core/api/api-error';
import { Profile } from '../../core/models/api.models';
import { LanguageSwitchComponent } from '../../shared/ui/language-switch.component';
import { ChangePasswordButtonComponent } from '../shell/change-password-button.component';
import { SessionsComponent } from './sessions.component';
import { ProfileNameComponent } from './profile-name.component';

/**
 * The staff profile (D68), one page in each staff area's rail (`/manage/profile`, `/counter/profile`, `/admin/profile`):
 * the name (R36), the language saved to the account and the password (R26). Staff hide no allergens, have no data to
 * download and are never deleted, only deactivated by the administrator (D42).
 */
@Component({
  selector: 'cc-staff-profile-page',
  imports: [ProfileNameComponent, LanguageSwitchComponent, ChangePasswordButtonComponent, SessionsComponent],
  template: `
    <main class="mx-auto max-w-staff px-4 py-6 md:px-8 md:py-8 xl:px-12">
      <h1 class="font-display text-page font-bold text-fg" i18n="@@profile.title">Profile</h1>
      <div class="mt-6 max-w-4xl divide-y divide-rim rounded-lg border border-rim bg-surface">
        <section class="p-4 lg:p-5 md:grid md:grid-cols-[15rem_minmax(0,1fr)] md:gap-8" aria-labelledby="profile-name-title">
          <div>
            <h2 id="profile-name-title" class="font-display text-section font-bold text-fg" i18n="@@me.account">Account</h2>
          </div>
          <div class="mt-3 min-w-0 md:mt-0">
            @if (profile(); as current) {
              <cc-profile-name [profile]="current" (saved)="profile.set($event)" />
            } @else if (loadError()) {
              <p role="alert" class="text-sm font-semibold text-danger">{{ loadError() }}</p>
            } @else {
              <p class="text-sm text-fg-muted" i18n="@@profile.loading">Loading your profile.</p>
            }
          </div>
        </section>
        <section class="p-4 lg:p-5 md:grid md:grid-cols-[15rem_minmax(0,1fr)] md:gap-8" aria-labelledby="profile-language-title">
          <div>
            <h2 id="profile-language-title" class="font-display text-section font-bold text-fg" i18n="@@language.title">Language</h2>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@profile.languageHint">Saved to your account. Changing it reloads the page.</p>
          </div>
          <div class="mt-3 min-w-0 md:mt-0">
            <cc-language-switch (saved)="profile.set($event)" />
          </div>
        </section>
      </div>
      <div class="mt-6 max-w-4xl divide-y divide-rim rounded-lg border border-rim bg-surface">
        <section class="p-4 lg:p-5 md:grid md:grid-cols-[15rem_minmax(0,1fr)] md:gap-8" aria-labelledby="profile-password-title">
          <div>
            <h2 id="profile-password-title" class="font-display text-section font-bold text-fg" i18n="@@password.change">Change password</h2>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@me.passwordHint">Your other devices are signed out when it changes.</p>
          </div>
          <div class="mt-3 min-w-0 md:mt-0">
            <cc-change-password-button />
          </div>
        </section>
        <section class="p-4 lg:p-5 md:grid md:grid-cols-[15rem_minmax(0,1fr)] md:gap-8" aria-labelledby="profile-sessions-title" data-sessions-section>
          <div>
            <h2 id="profile-sessions-title" class="font-display text-section font-bold text-fg" i18n="@@sessions.title">Where you are signed in</h2>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@sessions.hint">Sign out a device you no longer use, or every device at once.</p>
          </div>
          <div class="mt-3 min-w-0 md:mt-0">
            <cc-sessions />
          </div>
        </section>
      </div>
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
