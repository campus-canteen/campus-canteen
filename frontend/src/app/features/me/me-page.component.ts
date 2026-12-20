import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { AccountsApiService } from '../../core/api/accounts-api.service';
import { problemMessage } from '../../core/api/api-error';
import { Profile } from '../../core/models/api.models';
import { AllergenFilterStore } from '../../core/state/allergen-filter.store';
import { IconComponent } from '../../shared/icon.component';
import { LanguageSwitchComponent } from '../../shared/ui/language-switch.component';
import { AllergenFilterComponent } from '../menu/allergen-filter.component';
import { ProfileNameComponent } from '../profile/profile-name.component';
import { emailLanguageText } from '../profile/email-language';
import { AccountCardComponent } from '../shell/account-card.component';
import { ChangePasswordComponent } from '../shell/change-password.component';
import { SessionsComponent } from '../profile/sessions.component';
import { ThemeSwitchComponent } from '../shell/theme-switch.component';
import { DeleteAccountComponent } from './delete-account.component';
import { EmailNotificationsComponent } from './email-notifications.component';
import { FavouriteDishesComponent } from './favourite-dishes.component';
import { MyDataComponent } from './my-data.component';

/**
 * The student's Me, the profile (D68): the account and Sign out, My orders, Wallet and Spending (a phone's bottom bar has
 * no room for them), the name (R36), the allergens hidden on the menu (the menu's own filter, saved to the account by
 * `AllergenFilterStore`), the dishes starred on the menu (R43), the password (R26, PW3), the theme, the language (D57; the switch saves it to the account,
 * and a line says which language the emails come in), the notifications also sent by email (R40, D70), *Download my
 * data* and *Delete my account* (R37).
 */
@Component({
  selector: 'cc-me-page',
  imports: [
    RouterLink, IconComponent, AccountCardComponent, ChangePasswordComponent, ThemeSwitchComponent, LanguageSwitchComponent, ProfileNameComponent,
    AllergenFilterComponent, MyDataComponent, DeleteAccountComponent, EmailNotificationsComponent, FavouriteDishesComponent,
    SessionsComponent
  ],
  template: `
    <main class="mx-auto max-w-2xl px-4 py-8 md:px-8 md:py-12">
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl" i18n="@@me.title">Me</h1>
      <section class="mt-8 rounded-lg border border-rim bg-surface p-4" aria-labelledby="account-title">
        <h2 id="account-title" class="sr-only" i18n="@@me.account">Account</h2>
        <cc-account-card />
      </section>
      <a routerLink="/orders" class="mt-8 flex min-h-tap items-center gap-3 rounded-lg border border-rim bg-surface px-4 py-4 text-base font-semibold text-fg no-underline transition-colors duration-quick ease-out hover:bg-sunken">
        <cc-icon name="list" /><span class="flex-1" i18n="@@nav.myOrders">My orders</span><span class="text-sm font-normal text-fg-muted" i18n="@@me.ordersHint">Cancel until the cutoff</span>
      </a>
      <a routerLink="/wallet" class="mt-3 flex min-h-tap items-center gap-3 rounded-lg border border-rim bg-surface px-4 py-4 text-base font-semibold text-fg no-underline transition-colors duration-quick ease-out hover:bg-sunken" data-wallet-link>
        <cc-icon name="wallet" /><span class="flex-1" i18n="@@nav.wallet">Wallet</span><span class="text-sm font-normal text-fg-muted" i18n="@@me.walletHint">Balance and history</span>
      </a>
      <!-- Its name and hint never hold another row's name: the tests find a row by a part of its name. -->
      <a routerLink="/spending" class="mt-3 flex min-h-tap items-center gap-3 rounded-lg border border-rim bg-surface px-4 py-4 text-base font-semibold text-fg no-underline transition-colors duration-quick ease-out hover:bg-sunken" data-spending-link>
        <cc-icon name="chart" /><span class="flex-1" i18n="@@spending.title">Spending</span><span class="text-sm font-normal text-fg-muted" i18n="@@me.spendingHint">By month and by dish</span>
      </a>
      <section class="mt-8 rounded-lg border border-rim bg-surface p-4" aria-labelledby="profile-title">
        <h2 id="profile-title" class="font-display text-xl font-bold text-fg" i18n="@@me.nameTitle">Name and email</h2>
        @if (profile(); as current) {
          <cc-profile-name class="mt-3" [profile]="current" (saved)="profile.set($event)" />
        } @else if (loadError()) {
          <p role="alert" class="mt-3 text-sm font-semibold text-danger">{{ loadError() }}</p>
        } @else {
          <p class="mt-3 text-sm text-fg-muted" i18n="@@profile.loading">Loading your profile.</p>
        }
      </section>
      <section class="mt-8" aria-labelledby="allergens-title" data-me-allergens>
        <h2 id="allergens-title" class="font-display text-xl font-bold text-fg" i18n="@@me.allergens.title">Allergens</h2>
        <p class="mb-3 mt-1 text-sm text-fg-muted" i18n="@@me.allergens.hint">Saved to your account: the menu hides the same dishes on every device.</p>
        <cc-allergen-filter [avoided]="allergens.avoided()" (toggleAllergen)="allergens.toggle($event)" />
        <div aria-live="polite">
          @if (allergens.syncFailed()) { <p role="alert" class="mt-2 text-sm font-semibold text-danger" i18n="@@me.allergens.notSaved">Your choice could not be saved to your account. It still applies on this device.</p> }
        </div>
      </section>
      <section class="mt-8" aria-labelledby="favourites-title" data-me-favourites>
        <h2 id="favourites-title" class="font-display text-xl font-bold text-fg" i18n="@@favourites.title">Favourite dishes</h2>
        <p class="mb-3 mt-1 text-sm text-fg-muted" i18n="@@favourites.hint">The menu shows them first in their group.</p>
        <cc-favourite-dishes />
      </section>
      <section class="mt-8 rounded-lg border border-rim bg-surface p-4" aria-labelledby="emails-title" data-me-emails>
        <h2 id="emails-title" class="font-display text-xl font-bold text-fg" i18n="@@emails.title">Email notifications</h2>
        <p class="mb-3 mt-1 text-sm text-fg-muted" i18n="@@emails.hint">Every notification shows under the bell. Choose which ones also come by email.</p>
        @if (profile(); as current) {
          <cc-email-notifications [profile]="current" (saved)="profile.set($event)" />
        }
      </section>
      <section class="mt-8 rounded-lg border border-rim bg-surface p-4" aria-labelledby="password-title">
        <h2 id="password-title" class="font-display text-xl font-bold text-fg" i18n="@@password.change">Change password</h2>
        <p class="mb-4 mt-1 text-sm text-fg-muted" i18n="@@me.passwordHint">Your other devices are signed out when it changes.</p>
        <cc-change-password />
      </section>
      <section class="mt-8 rounded-lg border border-rim bg-surface p-4" aria-labelledby="sessions-title" data-sessions-section>
        <h2 id="sessions-title" class="font-display text-xl font-bold text-fg" i18n="@@sessions.title">Where you are signed in</h2>
        <p class="mb-4 mt-1 text-sm text-fg-muted" i18n="@@sessions.hint">Sign out a device you no longer use, or every device at once.</p>
        <cc-sessions />
      </section>
      <section class="mt-8 rounded-lg border border-rim bg-surface p-4" aria-labelledby="theme-title">
        <h2 id="theme-title" class="font-display text-xl font-bold text-fg" i18n="@@shell.theme">Theme</h2>
        <p class="mb-3 mt-1 text-sm text-fg-muted" i18n="@@me.themeHint">Device follows your phone or computer's light or dark setting.</p>
        <cc-theme-switch />
      </section>
      <section class="mt-8 rounded-lg border border-rim bg-surface p-4" aria-labelledby="language-title">
        <h2 id="language-title" class="font-display text-xl font-bold text-fg" i18n="@@language.title">Language</h2>
        <p class="mb-3 mt-1 text-sm text-fg-muted" i18n="@@language.hint">Changing the language reloads the page. Your ticket stays as it is.</p>
        <cc-language-switch (saved)="profile.set($event)" />
        @if (emailLanguage()) { <p class="mt-3 text-sm text-fg-muted" data-email-language>{{ emailLanguage() }}</p> }
      </section>
      <section class="mt-8 rounded-lg border border-rim bg-surface p-4" aria-labelledby="data-title">
        <h2 id="data-title" class="font-display text-xl font-bold text-fg" i18n="@@me.data.title">Your data</h2>
        <p class="mb-3 mt-1 text-sm text-fg-muted" i18n="@@me.data.hint">One file with your account, orders, ratings, ticket and wallet.</p>
        <cc-my-data />
      </section>
      <section class="mt-8 rounded-lg border border-danger/40 bg-surface p-4" aria-labelledby="delete-title">
        <h2 id="delete-title" class="font-display text-xl font-bold text-fg" i18n="@@me.delete.title">Delete your account</h2>
        <p class="mb-3 mt-1 text-sm text-fg-muted" i18n="@@me.delete.hint">First cancel or collect any order still to collect, and ask the counter staff to pay out your wallet.</p>
        <cc-delete-account [email]="profile()?.email ?? ''" />
      </section>
    </main>
  `
})
export class MePageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly accounts = inject(AccountsApiService);
  readonly allergens = inject(AllergenFilterStore);
  readonly profile = signal<Profile | null>(null);
  readonly loadError = signal('');
  readonly emailLanguage = computed(() => emailLanguageText(this.profile()));

  constructor() {
    this.accounts.getProfile().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: profile => this.profile.set(profile),
      error: (error: unknown) => this.loadError.set(problemMessage(error, $localize`:@@profile.loadFailed:Your profile could not be loaded. Try again.`))
    });
  }
}
